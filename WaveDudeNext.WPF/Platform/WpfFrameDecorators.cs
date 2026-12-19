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

using NLog;
using WaveDudeNext.Model;
using WaveDudeNext.Probes;
using WaveDudeNext.Runs;
using WaveDudeNext.UI;
using WaveDudeNext.WPF.Rendering;

namespace WaveDudeNext.WPF.Platform;

/// <summary>
/// What WPF draws over an export's frames (<see cref="IFrameDecorators"/>): the text labels marked for the export
/// (<see cref="TextLabelPainter"/>, 2026-12-11), the probe graph boxes and markers (<see cref="ProbeGraphPainter"/>) and the
/// source markers (<see cref="SourceMarkerPainter"/>), the last two when the project's display settings ask for them; the
/// labels lowest, then the sources, under the probes' markers and boxes, as in the preview, where the boxes lie over every
/// handle. The painters rasterise with WPF on the export's own thread, a single-threaded apartment.
/// </summary>
public sealed class WpfFrameDecorators : IFrameDecorators
{
	private static readonly ILogger Logger = LogManager.GetLogger(typeof(WpfFrameDecorators).FullName!);

	/// <inheritdoc/>
	public IFrameDecorator Create(Project project, RunSpec spec, IReadOnlyList<ProbeTrace> traces) => new Decorator(project, spec, traces);

	private sealed class Decorator : IFrameDecorator
	{
		private readonly ProbeGraphPainter? _probes;
		private readonly SourceMarkerPainter? _sources;
		private readonly TextLabelPainter? _labels;

		public Decorator(Project project, RunSpec spec, IReadOnlyList<ProbeTrace> traces)
		{
			Display display = project.Display;
			// the text labels marked for the export (2026-12-11), under the markers and graph boxes, as the preview draws them
			_labels = new TextLabelPainter(project, spec.Width, spec.Height) is { IsEmpty: false } labels ? labels : null;
			_probes = display.ProbeGraphsInExport || display.ProbeMarkersInExport ? new ProbeGraphPainter(project, spec, traces, display.ProbeGraphsInExport, display.ProbeMarkersInExport) : null;
			_sources = display.SourceMarkersInExport ? new SourceMarkerPainter(project, spec.Width, spec.Height) : null;
			if (_sources is { IsEmpty: true })
			{
				Logger.Debug("Export source markers: none (no enabled source)");
				_sources = null;
			}
		}

		public Action<int, Memory<int>>? For(FrameLayer layer)
		{
			Action<int, Memory<int>>? probes = _probes?.For(layer == FrameLayer.Field ? ProbeLayer.Field : ProbeLayer.Intensity);
			SourceMarkerPainter? sources = _sources;
			TextLabelPainter? labels = _labels;
			return sources == null && labels == null ? probes : (frame, pixels) =>
			{
				labels?.Paint(pixels);
				sources?.Paint(pixels);
				probes?.Invoke(frame, pixels);
			};
		}
	}
}
