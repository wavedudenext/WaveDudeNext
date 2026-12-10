// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Alexander Graef <alex@graef.cc>
//
// This file is part of WaveDude Next, a 2D wave simulator.
//
// Based on the work of
//   Jeroen Vleggaar (Huygens Optics), author of Wave Dude 2D, Copyright (C) 2026
//     <https://www.youtube.com/@HuygensOptics>, <https://www.huygensoptics.com>
//   0x23 (Diffraction Limited), author of WaveSimulator2D
//     <https://www.youtube.com/@DiffractionLimited>, <https://github.com/0x23/WaveSimulator2D>
//
// WaveDude Next is free software: you can redistribute it and/or modify it under
// the terms of the GNU General Public License as published by the Free Software
// Foundation, either version 3 of the License, or (at your option) any later
// version. It is distributed WITHOUT ANY WARRANTY. See the LICENSE.md file or
// <https://www.gnu.org/licenses/>.

namespace WaveDudeNext.Probes;

/// <summary>
/// A correlation detector's second-order coherence (2026-12-01, Jeroen's request): fed the field at its two sites A and B step by
/// step, it averages each site's square over a window of steps into an intensity, and correlates the two intensities over the
/// delays τ = −range..+range, g⁽²⁾(τ) = ⟨I_A(t)·I_B(t+τ)⟩ / (⟨I_A⟩⟨I_B⟩), where ⟨⟩ is the mean over every step since the
/// first step at which both sites are lit (<see cref="LightThreshold"/>; each delay over the pairs it has); in photon mode the same of detections drawn from the intensities
/// (see the photon constructor). 1 for uncorrelated fluctuations or a steady intensity, above 1 where
/// the intensities rise together (bunching), below 1 where one falls as the other rises. A positive τ pairs A with B later.
/// <see cref="Histogram"/> averages the delays into bars of a bin, one centred on τ = 0. Exact sums in doubles, so the result
/// of a run fed in batches is the result of one fed step by step. Not thread-safe: the run's worker alone.
/// </summary>
public sealed class IntensityCorrelator
{
	private readonly int _range;
	private readonly int _window;
	// the field's squares of the last window at each site, and their sums
	private readonly double[] _squaresA, _squaresB;
	private double _sumA, _sumB;
	private long _fed;
	// the last range + 1 intensities of each site, the newest at _intensities % (range + 1)
	private readonly double[] _historyA, _historyB;
	private long _intensities;
	// per delay τ + range: the sum of the products and their number
	private readonly double[] _products;
	private readonly long[] _pairs;
	private double _totalA, _totalB;
	// photon mode: each site's process and the expectation it has been counted up to
	private readonly PoissonProcess? _clicksA, _clicksB;
	private readonly double _sensitivity;
	private double _expectedA, _expectedB;
	// the step at which both sites first rose above the light threshold; −1 while not yet
	private long _triggeredAt = -1;

	/// <summary>A correlator of delays up to ±<paramref name="range"/> steps over intensities averaged across <paramref name="window"/> steps.</summary>
	public IntensityCorrelator(int range, int window)
	{
		_range = Math.Max(1, range);
		_window = Math.Max(1, window);
		_squaresA = new double[_window];
		_squaresB = new double[_window];
		_historyA = new double[_range + 1];
		_historyB = new double[_range + 1];
		_products = new double[2 * _range + 1];
		_pairs = new long[2 * _range + 1];
	}

	/// <summary>
	/// A correlator in photon mode (2026-12-01, Jeroen's request): each step, each site's intensity times
	/// <paramref name="sensitivity"/> is the expectation of its detections that step, drawn by its own Poisson process
	/// (<paramref name="clicksA"/>, <paramref name="clicksB"/>) as a counting detector draws them; the detections are correlated
	/// in the intensities' place, so the histogram is the coincidences per delay over the accidentals', g⁽²⁾ as a Hanbury
	/// Brown–Twiss experiment measures it, noisy and building up over the run.
	/// </summary>
	public IntensityCorrelator(int range, int window, double sensitivity, PoissonProcess clicksA, PoissonProcess clicksB) : this(range, window)
	{
		_sensitivity = Math.Max(0.0, sensitivity);
		_clicksA = clicksA;
		_clicksB = clicksB;
	}

	/// <summary>Detections counted at site A so far (photon mode; 0 otherwise).</summary>
	public long DetectionsA => _clicksA?.Count ?? 0;

	/// <summary>Detections counted at site B so far (photon mode; 0 otherwise).</summary>
	public long DetectionsB => _clicksB?.Count ?? 0;

	/// <summary>
	/// The intensity above which a site counts as lit. The field ahead of a wave is not exactly 0 on the grid: the stencil
	/// carries rounding-sized values ahead of the front, far below any light a source sends.
	/// </summary>
	public const double LightThreshold = 1e-12;

	/// <summary>The step (counted from the first fed) at which correlating began, a window after both sites were first lit; −1 while not yet.</summary>
	public long LitAt { get; private set; } = -1;

	/// <summary>The delays reach ±this many steps.</summary>
	public int Range => _range;

	/// <summary>Steps of intensity correlated so far (after the first full window).</summary>
	public long Samples => _intensities;

	/// <summary>Takes one step's field at site A and at site B.</summary>
	public void Add(float fieldA, float fieldB)
	{
		int slot = (int)(_fed % _window);
		double a = (double)fieldA * fieldA, b = (double)fieldB * fieldB;
		_sumA += a - _squaresA[slot];
		_sumB += b - _squaresB[slot];
		_squaresA[slot] = a;
		_squaresB[slot] = b;
		_fed++;
		if (_fed < _window)
		{
			return;
		}
		// a running sum drifts by rounding; it is made again from the window once a window
		if (_fed % _window == 0)
		{
			_sumA = 0.0;
			_sumB = 0.0;
			for (int k = 0; k < _window; k++)
			{
				_sumA += _squaresA[k];
				_sumB += _squaresB[k];
			}
		}
		double intensityA = Math.Max(0.0, _sumA / _window), intensityB = Math.Max(0.0, _sumB / _window);
		if (LitAt < 0)
		{
			// nothing is correlated before both sites are lit (2026-12-01, Jeroen's choice): the dark steps before the light
			// arrives would count in the means and lift g(2) at every delay, by 1 over the share of the time that was lit. The
			// trigger is the light, not a detection: in photon mode the detections are drawn from here on, and starting at a
			// first detection would make that step a coincidence of its own. Correlating begins a window after the trigger, so
			// every intensity correlated is averaged over lit steps only, none still rising as the window fills with light
			if (_triggeredAt < 0)
			{
				if (intensityA <= LightThreshold || intensityB <= LightThreshold)
				{
					return;
				}
				_triggeredAt = _fed;
			}
			if (_fed < _triggeredAt + _window)
			{
				return;
			}
			LitAt = _fed;
		}
		if (_clicksA != null && _clicksB != null)
		{
			// photon mode: this step's detections at each site in the intensities' place
			int countA = _clicksA.Count, countB = _clicksB.Count;
			_expectedA += intensityA * _sensitivity;
			_expectedB += intensityB * _sensitivity;
			intensityA = _clicksA.CountUpTo(_expectedA) - countA;
			intensityB = _clicksB.CountUpTo(_expectedB) - countB;
		}
		int length = _range + 1;
		int now = (int)(_intensities % length);
		_historyA[now] = intensityA;
		_historyB[now] = intensityB;
		_totalA += intensityA;
		_totalB += intensityB;
		_intensities++;
		// every delay this step completes: A then, B now (τ ≥ 0); A now, B then (τ < 0)
		long reach = Math.Min(_range, _intensities - 1);
		for (int tau = 0; tau <= reach; tau++)
		{
			int then = (now - tau + length) % length;
			_products[_range + tau] += _historyA[then] * intensityB;
			_pairs[_range + tau]++;
			if (tau > 0)
			{
				_products[_range - tau] += intensityA * _historyB[then];
				_pairs[_range - tau]++;
			}
		}
	}

	/// <summary>g⁽²⁾(τ) for τ = −range..+range (index τ + range); 0 where a delay has no pairs yet or an intensity no mean.</summary>
	public double[] Values()
	{
		var values = new double[2 * _range + 1];
		double norm = _intensities > 0 ? _totalA / _intensities * (_totalB / _intensities) : 0.0;
		if (norm <= 0.0)
		{
			return values;
		}
		for (int k = 0; k < values.Length; k++)
		{
			values[k] = _pairs[k] > 0 ? _products[k] / _pairs[k] / norm : 0.0;
		}
		return values;
	}

	/// <summary>
	/// The histogram of <paramref name="bin"/> steps of delay a bar: bar k (index k + K, K = range / bin) holds the delays
	/// rounding to k × bin, their products and pairs pooled, so bar 0 is centred on τ = 0 and the outer bars reach ±K × bin.
	/// </summary>
	public float[] Histogram(int bin)
	{
		bin = Math.Clamp(bin, 1, _range);
		int bars = _range / bin;
		var products = new double[2 * bars + 1];
		var pairs = new long[2 * bars + 1];
		for (int tau = -_range; tau <= _range; tau++)
		{
			int k = (int)Math.Round((double)tau / bin, MidpointRounding.AwayFromZero);
			if (Math.Abs(k) > bars)
			{
				continue;
			}
			products[k + bars] += _products[tau + _range];
			pairs[k + bars] += _pairs[tau + _range];
		}
		var histogram = new float[2 * bars + 1];
		double norm = _intensities > 0 ? _totalA / _intensities * (_totalB / _intensities) : 0.0;
		if (norm > 0.0)
		{
			for (int k = 0; k < histogram.Length; k++)
			{
				histogram[k] = pairs[k] > 0 ? (float)(products[k] / pairs[k] / norm) : 0f;
			}
		}
		return histogram;
	}
}
