# Changes since 0.1.4

What is new and different in this version against the 0.1.4 release. The [manual](MANUAL.md) describes every feature
in full.

## Simulation

- **Perfectly matched edges.** A third edge mode beside Open and Reflective: the damping rim becomes a perfectly
  matched layer, which absorbs waves arriving at any angle far better than the rim alone. It runs on the CPU, the GPU
  (OpenCL) and in the browser (WebGPU).
- **Active media.** Any shape of glass can be an active medium: a material with an emission line, a pump, an inversion
  and a lifetime. Presets make it a **laser gain medium** (pumped, it amplifies waves near its emission line), a
  **fluorescent object** (it absorbs light above its line and glows afterwards, with optional photobleaching) or a
  **saturable absorber** (it absorbs at its line until a little light bleaches it, the key to a passively Q-switched
  laser).
- **Non-linear materials.** A second- or third-order non-linearity makes harmonics of the waves that pass a part.
- **Dispersive materials.** A material's index can depend on the frequency, normal or anomalous, so pulses spread
  and colours separate.

## Parts

- **Multi-slit**, in the Diffraction gratings submenu: a plate with a row of slits, a double slit when new.
- **Text label**: a line of text, or several, over the pictures and in exported videos and pictures, in a font, size,
  colour and effect (none, drop shadow, outline) of your choice. It is not an optical element: the waves pass it.
- The Add part menu has entries for the four materials (Laser gain medium, Non-linear material, Fluorescent object,
  Saturable absorber), each a rectangle with the material set up, and the shapes in a Geometric shapes submenu.
- New icons for the active-media parts.

## Probes

- **Correlation detector, g(2)**: correlates the intensities at the two ends of its line over a delay, as in the
  Hanbury Brown and Twiss experiment, from the intensities or from single detections. Its line is drawn as an arrow on
  the pictures and in exports.
- **Spectrum graphs**: a point probe and a counting detector can show their recording as a spectrum, with a time
  constant, an averaged spectrum, a maximum frequency and smoothing.
- A **Standard probe** submenu of the probes most often wanted, each set up for its measurement.

## Groups

- Sources, parts and probes can be **grouped**, so they move and turn as one: select them and choose Group > New
  group. Groups are deliberately simple: an item belongs to one group at the most, and there are no groups within
  groups.
- A group has its own handle and lever on the pictures, and a form with its name, an Enabled box for all its members,
  its centre and rotation, and Re-centre.
- **Edit within group**: double-click a member's handle or row (or press Enter on its handle, or use the Group submenu)
  to move or turn that one member alone; it is drawn in cyan while you do.
- Copying a group copies its members with it.

## Examples

- Eleven new examples: two g(2) correlations, the spectral bandwidth of CW and short pulses, a stable CW laser cavity,
  a passively Q-switched laser, a saturable absorber and pulse width, a non-linear crystal, positive and negative
  dispersion, dispersion in a tube, time-resolved fluorescence and a fluorescence spectrum measurement.
- The examples are ordered by subject in seven submenus (Sources and coherence, Lenses and imaging, Gratings and
  filters, Meta surfaces and diffusers, Guides and logic, Detectors and statistics, Lasers and active media), numbered
  by subject: 2.1 is the first example on lenses and imaging. An opened example's title carries that number.

## Forms

- Part forms in the order Description, General, Position; the sections' headers on a band of their own; the Material
  section closed at the start.
- A source's rotation is in its Position section, for every kind of source but a point source.
- Labels and descriptions of the settings checked and completed in all four languages.

## Manual

- New sections: Non-linear material, Active medium with the settings that matter most for a gain medium, a fluorescent
  material and a saturable absorber, Multi-slit, Text label, Spectrum graphs, Correlation detector and a chapter on
  Groups.
- The Examples list follows the new numbering by subject.
