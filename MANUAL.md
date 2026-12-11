# WaveDude Next manual

<!-- The figures are drawn by _tools/ui_check/Screenshots.ps1 from the example projects; the numbers in the lists are the badges of the figure above them. -->

WaveDude Next simulates waves on a two-dimensional canvas. You place sources, put lenses, mirrors, fibres and other optical parts in their way, and watch the wave field and the intensity build up frame by frame. Probes measure the wave at a point or along a line, and a finished run can be exported as a video, as an image sequence or as raw data.

For a first impression, open one of the projects under File > Examples and press Play (Space). The pictures follow the run while it is computed; drag the playhead on the timeline to look at any frame, and change a source or a part to see the run start over with your change.

This manual is also in the program: Help > Manual or F1 opens it, the contents on the left take you to a section, Esc closes it.

## The main window

![main-window](Assets/main-window.svg)

The main window with an example project at frame 1200.

1. **Menu bar**: The File, Edit, View, Simulation and Help menus; see [The menus](#the-menus). Press F10 or Alt to use them from the keyboard.
2. **Project pane**: The tree of everything in the project: the scene and the settings at the top, then the sources, the optical parts, the probes and the colour schemes. Click a row to edit it; see [The project tree](#the-project-tree).
3. **Properties pane**: The form of the selected object. Hover over a box for a short explanation of the setting.
4. **Field picture**: The wave field at the frame shown: the displacement of the wave at every pixel, positive and negative in the colours of the field's colour scheme.
5. **Intensity picture**: The intensity: the wave's energy averaged over the last steps, so it shows where the light goes, much as a long exposure would.
6. **Header strip of a picture**: The title, the brightness box and Auto, which fits the brightness to the frame shown; see [The preview](#the-preview).
7. **Timeline**: Your position in the run. Click or drag to scrub; drag a bracket to move the start or end of the export range. Left/Right step a frame, PageUp/PageDown ten, Home/End jump to the start/end of the range. See [The timeline](#the-timeline).
8. **Transport controls**: Run, play and pause, frame steps, the in and out points, loop and live, the position as frame and step, the playback speed, and which pictures are shown and how.
9. **Status bar**: Shows the last entry in the log. Double-click opens the Messages pane. Colour changes for warnings and errors.

The panes can be arranged as you like: drag a pane by its title to another side of the window, or use the controls at the right of its title to move or close it; View > Panes brings a closed pane back. The arrangement is kept for the next start, as are the theme, the language and the preview settings of the View menu.

Everything can be done from the keyboard: Tab moves through the controls of the panes and the handles on the pictures, the arrow keys move within the tree and along the timeline and nudge a handle, and every menu entry shows its shortcut.

### The project tree

![project-tree](Assets/project-tree.svg)

The Project pane with the example project.

1. **Pane title**: You can reposition the pane by dragging it. The controls on the right allow you to move or close the pane.
2. **Add a source**: Add a source to the project. It lands at the centre of the canvas shown; drag it from there or type its position. See [Sources](#sources).
3. **Add a probe**: Add a probe to the project, at the centre of the canvas as well. See [Probes](#probes).
4. **Add a part**: Shows a submenu of possible optical parts to add to the project. See [Optical parts](#optical-parts).
5. **Move the selected object up**: Move up (Alt+Up). Rows can also be dragged to reorder them.
6. **Move the selected object down**: Move down (Alt+Down).
7. **Remove the selected object**: Remove (Del).
8. **Project**: The root of the current project. Its form holds the random seed and a description; see [Project settings](#project-settings).
9. **Scene**: Configure scene properties, such as the size, the edge configuration and damping, the overall refractive index, and scene sources.
10. **Simulation**: Configure simulation properties, such as the length of the simulation to run and the wave speed.
11. **Display**: Configure various properties of the appearance of the preview, the simulation render and export.
12. **Sources**: Sources emit waves of a specified wavelength and amplitude. The group holds every source of the project.
13. **Expand or collapse a group**: 
14. **Add to this group**: Adds a new item to the group, the same as the buttons above.
15. **Enabled**: Includes the object in runs: a source emits, a part is painted into the scene, a probe measures. Space on the row toggles it; a disabled object stays in the project, greyed.
16. **Move up**: Moves the row up within its group (Alt+Up).
17. **Move down**: Moves the row down (Alt+Down).
18. **Remove**: Removes the object (Del).
19. **Parts group**: The optical parts: lenses and mirrors, shapes, fibres, Bragg reflectors, Fresnel lenses, GRIN lenses, zone plates, diffusers, interference filters, diffraction gratings and logic gates, all painted into the scene.
20. **Probes group**: The probes, which measure the field or the intensity at a point or along a line and draw a graph over the pictures.
21. **Colour schemes group**: The colour schemes kept in this project; the Display settings pick one for each picture. See [Colour schemes](#colour-schemes).

You can select several rows: Ctrl+click adds a row or removes it (Insert or Ctrl+Space does the same for the focused row), Shift+click or Shift with the arrow keys selects a range, Ctrl+A selects everything. Remove, Duplicate and Enabled then act on the whole selection, and dragging one of the selected handles on the pictures moves them all together.

Below the probes, the Groups folder holds the project's groups; its plus adds an empty group at the centre of the canvas. See [Groups](#groups).

The row's context menu has the same commands as the buttons and more: Add source, Add part and Add probe; Add to or remove from selection and Select all; Enabled, Duplicate (Ctrl+D), Cut, Copy, Paste and Remove; Move up and Move down; the Group submenu, which puts the selection into a group or takes it out; and on a probe, Export probe data as CSV.

Objects can be dragged: drag a row within its group to reorder, onto a picture to put a copy where you drop it, or into the tree of another WaveDude Next window to copy it there. Cut, copy and paste (Ctrl+X, Ctrl+C, Ctrl+V) work on objects too, and the clipboard holds them as text, so a source can be pasted into a text editor and back. A pasted object lands behind the selected row and is renamed only when its name is already taken. A project file dropped anywhere on the window opens it.

Every change can be undone (Ctrl+Z) and redone (Ctrl+Y or Ctrl+Shift+Z) without limit, moves on the pictures included; a text box keeps its own undo while you type in it.

### The preview

![preview](Assets/preview.svg)

The preview: the field and intensity pictures of the example project at frame 1200.

1. **Field picture**: The field at the frame shown. The pictures are scaled to fit the pane. A thin line around a picture shows what a wave meets at the edge of the canvas: red for a reflecting wall, blue for a damping rim outside the canvas, nothing for an open edge.
2. **Brightness of the field picture**: How bright the field is drawn: a factor on the values before they are coloured. Type a number, or step it with the keys: Up and Down by two percent, PageUp and PageDown by a fifth.
3. **Auto brightness**: Fits the brightness once to the frame shown: the brightest half percent of it reaches the top of the colour scheme. The brightness then stays as it is.
4. **Intensity picture**: The intensity at the frame shown.
5. **Brightness of the intensity picture**: The same for the intensity.
6. **Auto brightness of the intensity picture**: The same for the intensity.
7. **Splitter between the pictures**: Drag or use the arrow keys to resize; double-click or Enter resets to half.
8. **Source handle**: A source on the pictures, here the one named Vertical source. Drag the handle to move the source; with the keyboard focus the arrow keys move it by a pixel, ten with Shift. A composite source also shows its emitters as dots and a lever to turn the array; Shift snaps it to 15 degrees.
9. **Part handle**: A part, here the mirror named Mirror background. Drag to move it, the arrow keys nudge it. A selected part also shows a lever for its angle and, by its kind, grips to resize it, the two surface handles of a lens, the points of an outline or the nodes and handles of a fibre, all of them draggable and reachable with Tab.
10. **Probe handle**: A probe, here the end A of a line probe. Drag to move it, the arrow keys nudge it. A probe appears on the picture of the layer it measures, a source on both.
11. **Probe graph box**: The graph of a probe over the picture. Drag it to move it, drag its corner to resize it; with the keyboard focus the arrow keys move it by a pixel, ten with Shift. A box left on the probe's point moves with the probe.

Click a handle to select its object; the tree and the Properties pane follow. Click on empty space to deselect, or drag there to select everything inside the rectangle, Shift adding to the selection and Ctrl toggling it; Ctrl+click adds or removes a single object. Del removes the selected objects. Esc during a drag puts everything back where it was. The Display settings have Handles in the preview and Labels in the preview, which hide the handles or the names of everything but the selected object.

A picture changes only when a frame for your position is ready; until then the last picture stays. When you edit the scene, a source or a part, the frame you are on is computed afresh with your change and shown as soon as it is ready, and a new run starts by itself a moment after your last change (Simulation > Re-run automatically after edits). A long wait dims the pictures under a spinner. Moving a probe or changing its graph needs no new run.

Right-click a picture for Brightness, Auto brightness, Export this frame and the exports of the run; see [Export](#export).

### The timeline

![timeline](Assets/timeline.svg)

The timeline with the playhead and the in and out points, and the transport controls.

1. **Playhead**: The position shown. Drag it, or click anywhere on the timeline to jump there.
2. **In point**: The start of the export range; drag the bracket to move it.
3. **Out point**: The end of the export range.
4. **Run the simulation**: Runs the simulation from the start (F5): every frame of the project as it is now. The pictures follow the run while it computes.
5. **Pause the simulation**: Pauses the run, and resumes it (F6).
6. **Play**: Plays the frames at the playback speed (Space). When there is no run yet, or the project has changed since the last one, Play starts a run and follows it.
7. **Pause**: Pauses playback (Space).
8. **One frame back**: Previous frame (,).
9. **One frame forward**: Next frame (.).
10. **Set the in point**: Starts the export range at this frame (I).
11. **Set the out point**: Ends the export range at this frame (O).
12. **Clear the in and out points**: Clears the export range: the whole run is exported (X).
13. **Loop**: Loops playback over the export range (L).
14. **Live**: Follows the newest frame while the run is in progress (F); scrubbing ends it.
15. **Position**: The frame shown and the last frame of the run.
16. **Step of the position**: The simulation step of the frame shown. A frame is kept every so many steps, as set by Visualize every in the Simulation settings.
17. **Playback speed**: Pick a factor or type one.
18. **Show the field**: Shows or hides the field picture.
19. **Show the intensity**: Shows or hides the intensity picture.
20. **Pictures side by side**: Field and intensity side by side.
21. **Pictures stacked**: Field above intensity.

The letter shortcuts work while the preview pane has the focus. The in and out points are the From step and To step of the Display settings, so they are saved with the project; the range is what File > Export writes and what Loop plays.

## The menus

The menu bar holds the File, Edit, View, Simulation and Help menus. Press F10 or Alt to open them from the keyboard; the entries show their shortcuts. The Add part menu of the project tree is described with the [optical parts](#optical-parts).

### The File menu

![menu-file](Assets/menu-file.svg)

The File menu.

1. **New Project**: Starts a new, empty project (Ctrl+N): a blank canvas with open edges and a damping rim around it, no sources yet.
2. **Open Project...**: Opens a project file (Ctrl+O): a WaveDude Next project (.wdproj), or a configuration.json of Wave Dude 2D, which is imported.
3. **Recent Projects**: The projects you opened last.
4. **Examples**: The example projects shipped with the program; see [Examples](#examples).
5. **Save**: Saves the project (Ctrl+S). The scene image is embedded in the file, so a project is one file.
6. **Save As...**: Saves the project under a new name (Ctrl+Shift+S).
7. **Export**: Videos, image sequences and data of the run; see [Export](#export).
8. **Export last**: Repeats the last export of a run in this session (Ctrl+E): the same pictures, format and file, without a dialog; an existing file is replaced.
9. **Close Project**: Closes the project; unsaved changes are asked about first.
10. **Exit**: Quits the program (Alt+F4); unsaved changes are asked about first.

#### Export

![menu-file-export](Assets/menu-file-export.svg)

The File > Export submenu.

1. **Export field...**: Writes the field over the export range (Ctrl+Shift+E) as a video or an image sequence.
2. **Export intensity...**: The same for the intensity (Ctrl+Shift+I).
3. **Export both...**: Both at once (Ctrl+Shift+B): two files, the field's and the intensity's, from one name.
4. **Export field frame...**: Writes the frame shown as one image of the field (Ctrl+Shift+F).
5. **Export intensity frame...**: The same for the intensity (Ctrl+Shift+G).

The file type in the Save dialog picks the format: an MP4 video (H.264), an MPEG-1 video, an uncompressed AVI, a QuickTime movie with the lossless Animation codec or the lossless PNG codec, a PNG or JPEG image sequence (one file per frame in a folder, numbered by the frame), or an OpenEXR sequence with the raw data: one 16-bit float channel per file, no colours, the intensity either as I or as √I, for NumPy, MATLAB, Octave or a viewer such as DJV. A frame export offers PNG, JPEG and the two OpenEXR kinds. JPEG is written with full colour resolution (4:4:4), so the fringes of a wave stay sharp.

What the pictures contain is set in the Display settings: the colour scheme, brightness and black level of each layer, the outline of the scene image, the probes' graphs and markers, the source markers, the frame rate and the quality of a video; see [Display](#display). An export always uses the full quality: when the preview was computed at a reduced resolution, with skipped frames or with 8-bit samples (View menu), or has no complete run of the project as it is now, the export computes its own frames at full quality while it writes them; the preview's run stays as it is. The dialog starts in the project's folder under the project's name, and after the first export where the last one went.

A probe's measurements are exported as CSV from the probe's context menu, in the tree or on its graph box; see [Probes](#probes).

#### Examples

The File > Examples submenu: the example projects shipped with the program, under seven subjects, each a submenu of its own. An entry's number is the subject's and its place in it: 2.1 is the first example about lenses and imaging. Each opens as an unsaved project named after its example; save it under your own name to keep your changes. Hover over an entry for its description.

![menu-file-examples](Assets/menu-file-examples.svg)

The Examples submenu with the first subject opened; its entries are described below.

**1. Sources and coherence**

- **1.1 Source Mirror Probe**: A simple omnidirectional pulsed source with a smoothed square intensity profile, reflected by a simple mirror surface. A probe measures the intensity profile near the surface.
- **1.2 Coherent source gaussian beam**: A composite source of 21 × 7 emitters that emits a continuous Gaussian beam.
- **1.3 Directional pulsed source**: A coherent pulsed assembly of sources that emits a directional stream of wave pulses.
- **1.4 3 sources 3 frequencies**: The geometric wave pattern of three sources of different frequencies.
- **1.5 Small incoherent source**: A small composite source of 5 × 5 emitters with random off widths and frequencies.
- **1.6 Large incoherent source**: A large composite source of more than 450 emitters that is incoherent in space and in time. The probes show that the intensity of an incoherent source varies strongly but averages out over time; Probe 2 shows the intensity falling as 1/r with the distance r from the source.
- **1.7 Random emitter lattice**: More than 800 sources spread over the whole canvas, emitting short random pulses of varying frequency.
- **1.8 Resonant wave in cavity**: Wave energy released at the centre of a cavity at almost its resonance frequency.
- **1.9 Laplacian dispersion**: The dispersion of the 9-point stencil, whose wave speed depends on the wavelength. Tick 4th-order Laplacian in the Simulation settings to remove it.
- **1.10 Hanbury Brown Twiss**: Switch on the small source and the two telescopes see strongly correlated signals; switch on the large source instead and the correlation disappears. It shows the area of coherence that the Hanbury Brown–Twiss experiment measures to find the ratio of a star's diameter to its distance.

**2. Lenses and imaging**

- **2.1 Beam expansion**: A beam expander of a GRIN lens and a large confocal lens.
- **2.2 Zone plate**: One source and a zone plate.
- **2.3 Pulse splitter**: A short coherent pulse divided by a beam splitter.
- **2.4 Sources with spherical mirror**: A pulse emitted from the centre of curvature of a mirror, reflected and returning to where it started, measured by timed probes. On the GPU this project runs very fast.
- **2.5 Test glass**: The interference pattern between two surfaces of a high refractive index close together under a small angle.
- **2.6 Ball lens**: A continuous point source and a ball lens of a high refractive index. Probe 2 shows the intensity falling as 1/r from the source, with the interference of some reflections on top.
- **2.7 Coherence and ball lens**: A coherent, directional source aimed at a ball lens of a high refractive index, showing a Gaussian beam and the Airy disc.
- **2.8 Lens vs Fresnel lens**: A Fresnel lens beside a standard lens, both with a short focal length. The Fresnel lens is much thinner, but its beam is not as clean.

**3. Gratings and filters**

- **3.1 Bragg reflector**: A Bragg reflector, each layer a quarter wavelength thick in its own index. Its reflectivity depends strongly on the angle.
- **3.2 Interference filter**: A quarter-wave stack that reflects most of a pulse at frequency 100 (a wavelength of 16 pixels) and passes frequency 50 (32 pixels) almost completely.
- **3.3 Blazed grating spectrometer**: A spectrometer with a blazed (echelette) grating, which diffracts the two wavelengths of a source under slightly different angles; the lens focuses them to two separate points. Switch on either source, or turn the grating, to see each wavelength.
- **3.4 Diffraction on a crystal lattice**: A high-frequency source lights a lattice, which diffracts it in particular directions, as a crystal does an X-ray beam. Turning the lattice changes the angles, from which its structure could be found.

**4. Meta surfaces and diffusers**

- **4.1 Three diffusers in a row**: A beam through three diffusers, each with another spatial wavelength of its roughness, the first the shortest. Switch them on and off one by one to see what each does.
- **4.2 Meta prism**: A directional source lights a meta prism. The field shows the turned wavefront clearly; with so few cells, the intensity is somewhat untidy.

**5. Guides and logic**

- **5.1 Resonant roundabout**: A resonant roundabout with two sources and two exits. Change the phase of one source by 180 degrees and the waves take the other exit.
- **5.2 Top up the tank**: Filling a tank with wave energy.
- **5.3 Wave in 2 boxes**: Two boxes joined by a narrow pipe through which the wave energy flows from left to right and back.
- **5.4 XOR AND OR logic**: Three optical logic gates chained together.
- **5.5 Fibres**: Three fibres: a single-mode fibre at the top, a narrow multi-mode fibre in the middle and a wide one at the bottom, with a line probe of the field and a point probe of the intensity.
- **5.6 Fibre cross over**: Two single-mode fibres side by side, their cores a dozen pixels apart: the evanescent field of one reaches into the other, so light launched into fibre A crosses into fibre B and back along the length, a directional coupler. The probe along A shows the beating, the probe across both cores the field there. Switch source A off and B on to launch from the other fibre.

**6. Detectors and statistics**

- **6.1 Meta lens with photomultiplier**: A weak pulsed source focused by a meta lens and detected by two photomultipliers, counting detectors. In the focus, where the intensity is high during a pulse, Photomultiplier 2 detects often; Photomultiplier 1, where the intensity is low, hardly at all.
- **6.2 Multi Pixel Photon Counter**: Two weak coherent sources make a diffraction pattern that an imaging detector builds up from single detections.
- **6.3 Fibre splitter with 2 PMs**: Pulses in a multi-mode fibre detected by two counting detectors, one at each end of the split.
- **6.4 G2 correlation of a coherent beam**: A g(2) correlation detector on a steady coherent beam: the detections at its two ends are independent, and g(2) stays at 1 at every delay.
- **6.5 G2 correlation of an incoherent beam**: The same with an incoherent broadband source: the photons arrive bunched, and g(2) rises above 1 around a delay of 0.
- **6.6 Spectral bandwidth of CW and short pulse**: A continuous source has a narrow spectrum, a source of very short pulses a broad one, as the spectrum probes show.

**7. Lasers and active media**

- **7.1 Stable CW laser cavity**: A long run: a laser with a weakly pumped gain medium starts up by itself from its spontaneous emission and settles to a steady beam. Exchanging the partial reflector for the interference mirror changes the intensity inside the cavity.
- **7.2 Passive Q-switched laser**: A pumped laser rod 12 pixels wide, a waveguide that carries one mode, between a full mirror on the left and a partial reflector on the right, its left end a saturable absorber. The absorber holds the laser back while the slow pump fills the upper level; once the rod's own emission is strong enough to bleach the absorber, the stored energy leaves in one short pulse, the absorber recovers and the cycle starts again.
- **7.3 Saturable absorber and pulse width**: A saturable absorber shortens the pulses that pass it. Compare the pulse width and intensity on both sides.
- **7.4 Non-linear crystal**: Harmonics generated in a crystal of second-order non-linearity (χ²): the source at frequency 50, lines at 100, 150, 200 and 250 in the spectrum probes.
- **7.5 Positive and negative dispersion**: Two overlapping sources make a pulse of a broad spectrum. In a medium of normal dispersion the pulse widens; in the second, of anomalous dispersion, it sharpens again, at the cost of much of its intensity.
- **7.6 Dispersion in a tube**: Dispersion in a tube of a strongly dispersive medium.
- **7.7 Time-resolved fluorescence**: A time-resolved measurement of fluorescence with a pulsed source: excitation at frequency 150 (a wavelength of 10.7 pixels), the fluorescence centred at 70 with a width of 30. Two probes measure the pulse and the fluorophore's decay.
- **7.8 Fluorescence spectrum measurement**: The spectrum of fluorescence under a continuous source, with the excitation and the fluorescence of 7.7, measured with a spectrum probe that averages and smooths.

### The Edit menu

![menu-edit](Assets/menu-edit.svg)

The Edit menu.

1. **Undo**: Takes the last change back (Ctrl+Z), without limit.
2. **Redo**: Does it again (Ctrl+Y or Ctrl+Shift+Z).
3. **Cut**: Cuts the selected objects to the clipboard (Ctrl+X).
4. **Copy**: Copies them (Ctrl+C), as text in the project's own format, so they can go into a text editor or another window as well.
5. **Paste**: Pastes objects behind the selected row (Ctrl+V); a copied Scene, Simulation or Display settings object replaces the project's when pasted on its row or on the project.
6. **Delete**: Removes the selected objects (Del).
7. **Select all**: Selects every source, part and probe of the project (Ctrl+A).

### The View menu

![menu-view](Assets/menu-view.svg)

The View menu. Its settings belong to the program, not to the project, and are kept between sessions.

1. **Panes**: Shows or hides the Project, Properties, Preview and Messages panes. The Messages pane lists the program's log with a search box, a filter per level and Copy for a bug report.
2. **Theme**: System, Light or Dark; System follows Windows.
3. **UI zoom**: 0.5x to 3x: the size of the program's windows, menus and text, for a large or a very sharp screen; 1x is the screen's own scale. It applies at once and is kept. The preview pictures keep the screen's pixels at any zoom.
4. **Language**: System, English, Deutsch, Français or Nederlands; the program switches at once.
5. **Preview resolution**: Full, Half or Quarter: the preview's run computes the canvas at a reduced size, faster and with less memory, for a weaker machine. An export always uses the full size.
6. **Preview frames**: Full, every second or every fourth frame kept by the preview's run; the timeline does not change.
7. **Preview samples**: 16-bit float keeps the full values, so the brightness can be changed after a run and every level of a gradient shows; 8-bit palette index stores each pixel as its colour at the brightness of the run's start, half the memory, and a brightness change then needs a new run, which starts by itself; the preview dithering is not available with 8-bit samples.
8. **Preview dithering**: With 16-bit samples, the pictures can be dithered as if the screen had 10, 12, 14 or 16 bits per channel, which hides the banding of dark gradients; on screen only, never in an export. This option is not available with 8-bit samples, which have nothing finer to dither. Off by default, except on a machine with plenty of memory (see below).

On its first start the program chooses the preview resolution, the preview frames, the preview samples and the dithering for the machine it runs on, once, and the View menu shows the choice. A machine with 32 GB of memory or more starts with 16-bit samples, dithered to 16 bits. A machine with less than 16 GB, with a hard disk under the cache file, without an OpenCL graphics card or with four processor threads or fewer starts at half resolution with every second frame and 8-bit samples. Every other machine starts at full resolution with every frame and 8-bit samples. Each setting can be changed here at any time.

The three choices differ in memory: a Full HD scene of 1920 × 1080 pixels run for 1500 frames, with the field and the intensity both kept, takes 11.6 GB with 16-bit samples at full resolution and every frame, 5.8 GB with 8-bit samples at full resolution and every frame, and 740 MB at half resolution with every second frame and 8-bit samples. The settings combine: half resolution divides a frame by four, quarter resolution by sixteen, every second or fourth frame divides their number the same way, and 8-bit samples halve each frame against 16-bit.

### The Simulation menu

![menu-simulation](Assets/menu-simulation.svg)

The Simulation menu.

1. **Run**: Runs the simulation from the start (F5).
2. **Pause**: Pauses the run, and resumes it (F6).
3. **Stop**: Stops the run (Shift+F5); the frames computed so far stay.
4. **Play**: Plays the frames at the playback speed, and pauses them (F7): the timeline's Play and Pause.
5. **Use the GPU (OpenCL)**: Computes on the graphics card, many times faster than the processor; the results are the same. Off, or without OpenCL, the processor is used. On by default.
6. **Re-run automatically after edits**: Starts a new run by itself a moment after you change the scene, a source or a part; off, you run by hand with F5 or Play. On by default.
7. **Warn when a run does not fit in RAM**: Asks before a run whose frames would not all fit in the memory the RAM cache may take. Tick the RAM cache size to Auto, half the resolution, half the frames or 8-bit samples, each with its effect shown, and Run applies them in the Simulation and View menus for this and later runs; Cancel leaves everything as it is. "Do not warn me again" switches this off. On by default.
8. **RAM cache size**: How much of the memory a run's frames may take: Auto decides from the free memory, or a share from 10 to 100 percent caps it; the frames beyond it go to a cache file on disk.

### The Help menu

![menu-help](Assets/menu-help.svg)

The Help menu.

1. **About WaveDude Next**: The version, the people whose work it is based on, the license, and the system information (processor, memory, OpenCL devices, video encoders) with a button that copies it for a bug report.
2. **Manual**: This manual (F1). F1 brings it to the front again, Esc closes it, and it closes with the main window.

## Project settings

The first rows of the project tree are the settings of the project as a whole: the Project row with the random seed and a description, the Scene (the canvas and what it is made of), the Simulation (how long and how precisely it runs) and the Display (how the pictures are coloured and what an export contains). A project is saved as one .wdproj file, the scene image embedded; the settings of the View and Simulation menus are the program's and are not in it.

### Project

![properties-project](Assets/properties-project.svg)

The project's own form.

1. **Format version**: The version of the project file format; older files are read and saved in the current one.
2. **Random seed**: The seed of every random decision in the project, the emitters' random offsets and the random gaps between bursts; the same seed reproduces the same frames.
3. **Description**: Free-text notes about the project. An example's description is what its menu entry shows.
4. **New seed**: Draws a fresh random seed.

### Scene

![properties-scene](Assets/properties-scene.svg)

The Scene form of a project with a scene image. The canvas is either blank, with its size and a uniform refractive index, or built from an image, in which every pixel's red is the refractive index (red 0 a mirror), green an emitting source and blue absorption; optical parts are painted over either.

1. **Mode**: Blank canvas of the given size, or a canvas built from the scene image.
2. **Scene image**: Image the canvas is built from: red = refractive index (red 0 = a mirror), green = sources, blue = damping. The name of the embedded image, or a path relative to the project folder.
3. **Image file**: Where the embedded image came from. The embedded image is what is simulated, so a missing file changes nothing; while the project is open, the file is watched and re-embedded when it changes, and on opening the project a changed file replaces the embedded image too.
4. **Embedded image**: The size of the embedded scene image; the canvas takes this size.
5. **Width**: Width of a blank canvas in pixels.
6. **Height**: Height of a blank canvas in pixels.
7. **Edges**: Open lets a wave leave the canvas, as if it sat in open space; Reflective is a hard wall, as in Wave Dude 2D; Perfectly matched (PML) surrounds the canvas with a perfectly matched layer, an absorber that takes in a wave at any angle with hardly any of it coming back: for a pulse from the canvas's centre about a fortieth of what the damping rim of the same thickness returns, and a sixth to a twelfth for a wave that runs almost along an edge.
8. **Damping edge**: Thickness in pixels of the absorbing frame: positive inside the canvas, where it shows as a dark margin; negative outside it, simulated but never shown. 0 turns it off. With Perfectly matched edges the layer always lies outside the canvas and is as thick as this number, whatever its sign; at 0 the edge is a hard wall. A new project has open edges with a rim outside.
9. **Refractive index**: Refractive index of a blank canvas, 1.0 to 2.55; the wave speed is 1/n pixels per step.
10. **Image source amplitude**: Peak amplitude of the image sources.
11. **The image buttons**: The dots pick an image file (PNG, BMP, JPEG, TIFF or GIF), which is embedded in the project; the save glyph writes the embedded image out to a file; the X drops the image and its path, leaving a blank canvas of the image's size.

### Simulation

![properties-simulation](Assets/properties-simulation.svg)

The Simulation form.

1. **Steps**: Total number of simulation steps in a run.
2. **Visualize every**: A frame is kept, exported and the probes are sampled every this many steps.
3. **Wave speed**: Nominal wave speed in pixels per step; only used to estimate wavelengths in the forms.
4. **Intensity time decay**: How long the intensity remembers: it is averaged over this × 100 / lowest source level steps.
5. **Source frequency scale**: Multiplier of the level-to-frequency mapping: ω = level / 255 × 0.5 × scale, in radians per step.
6. **Intensity scale**: Multiplier applied to the intensity values.

### Display

![properties-display](Assets/properties-display.svg)

The Display form: the Field and Intensity sections colour the two pictures, Preview sets what lies over them, Export what a video or image sequence contains.

1. **Colour scheme**: The same for the intensity picture.
2. **Brightness**: The same for the intensity.
3. **Black level**: The same for the intensity.
4. **Outline brightness**: The same for the intensity.
5. **Colour scheme**: The same for the intensity picture.
6. **Brightness**: The same for the intensity.
7. **Black level**: The same for the intensity.
8. **Outline brightness**: The same for the intensity.
9. **From step**: First simulation step of the exported range; 0 is the start of the run. The in point of the timeline.
10. **To step**: Last simulation step of the exported range; 0 means the end of the run. The out point of the timeline.
11. **Frame rate**: Frames per second of an exported video.
12. **Quality**: Encoder quality, 1 to 100.

## Sources

Sources emit the waves. A point source emits from one pixel; a composite source is an array of emitters around its position, which makes a beam, a directional pulse or an incoherent patch, as the examples show. Add a source with the first button of the project tree or its context menu; it lands at the centre of the canvas, and you move it by its handle on the pictures or by typing X and Y. A source's frequency is a level up to 255 on the scale of the scene image's green channel; the form shows the wavelength it gives in pixels. A source emits continuously or in bursts, and a disabled source is left out of a run.

### Source

![properties-source](Assets/properties-source.svg)

The form of a point source.

1. **Name**: Name shown in the project tree and on the canvas.
2. **Group**: The group the source belongs to: it moves and turns with the group. (none) for no group.
3. **X**: Horizontal position of the emitter, or of the array centre, in canvas pixels.
4. **Y**: Vertical position of the emitter, or of the array centre, in canvas pixels.
5. **Rotation**: Rotation in degrees, counter-clockwise on the screen: the direction a Gaussian beam or a plane wave travels, 0 to the right, or the turn of a composite source's grid about its position, 0 keeping the rows horizontal. On the pictures, the lever of a selected beam or composite source turns it. Greyed for a single point source, which has none.
6. **Frequency**: Random offsets, added per emitter: each emitter's level is offset by up to ± this amount. 0 turns it off.
7. **Amplitude**: Amplitude in percent, 0 to 100, decimals allowed.
8. **Phase**: Each emitter's phase is offset by up to ± this many degrees. 0 turns it off.
9. **Wavelength**: Estimated from the wave speed and the frequency (λ = c / f): emitters one wavelength apart radiate in phase along that direction. Holds for the 4th-order Laplacian; the 9-point stencil's speed varies with the frequency.
10. **Kind**: A point source, a Gaussian beam or a plane wave. A beam is a line of emitters across its direction, which emits forwards and backwards alike.
11. **Waist radius**: Radius of the beam at its waist in pixels, where the amplitude has fallen to 1/e and the intensity to 1/e².
12. **Focus distance**: Distance of the waist ahead of the source in pixels: 0 starts the beam at its waist, a positive distance focuses it, a negative one makes it diverge from a waist behind the source.
13. **Width**: Full width of the plane wave in pixels, the softened ends included.
14. **Soft edge**: Length over which the amplitude falls off at each end of the plane wave, in pixels. 0 gives hard ends, which diffract strongly.
15. **Medium index**: Refractive index of the medium the beam starts in, which sets the wavelength its phases are reckoned with.

The random offsets are drawn from the project's random seed, so a run repeats exactly; New seed on the Project form draws others.

### Composite source

![properties-composite-source](Assets/properties-composite-source.svg)

The same form for a composite source in pulsed mode: the pulse settings are in use, and the array settings shape the emitters, which the pictures show as dots. The random offsets make an incoherent source: with random off widths the emitters fire out of step, and with random frequencies and phases the pattern changes all the time, as in the examples of the small and the large incoherent source.

1. **Mode**: Emit continuously or in bursts.
2. **Pulse shape**: Envelope of each burst; pulsed mode only.
3. **Pulse width**: Length of each burst in cycles of the source frequency; pulsed mode only.
4. **Off width**: Length of the gap between bursts in cycles; pulsed mode only.
5. **Detach after step**: Simulation step at which the source fades out; -1 keeps it on for the whole run.
6. **Columns**: Number of emitters across. Odd counts keep the centre emitter on the source position.
7. **Rows**: Number of emitters down.
8. **Horizontal spacing**: Distance between neighbouring columns in canvas pixels.
9. **Vertical spacing**: Distance between neighbouring rows in canvas pixels.
10. **Frequency**: Each emitter's level is offset by up to ± this amount. 0 turns it off.
11. **Phase**: Each emitter's phase is offset by up to ± this many degrees. 0 turns it off.
12. **Off width**: Each gap between bursts is offset by up to ± this many cycles, re-drawn every period. 0 turns it off.
13. **Position**: Each emitter is moved by up to ± this many pixels in X and in Y. 0 turns it off.

## Optical parts

Optical parts are painted into the scene: a part of glass by its refractive index, a mirror reflecting everything, an absorber taking the wave in. Add one from the Add part menu of the project tree; it lands at the centre of the canvas, and you move it by its handle, turn it by its lever and, by its kind, resize it by grips, curve a lens by its surface handles or shape an outline or a fibre by its points. A part edit shows in the pictures as soon as the frame is computed, and the run starts over by itself. At the top of a part's form, a header shows or hides a description of its kind; it stays open or closed for every kind.

### The kinds of parts

![menu-add-part](Assets/menu-add-part.svg)

The Add part menu of the project tree.

1. **Lens**: A lens or a mirror: a strip of the diameter between two spherical surfaces, each bulging outward, flat or hollow by the sign of its radius, the centre thickness apart. As a mirror it reflects everything; as a lens it refracts by its index, with an anti-reflection coating and absorption if wanted.
2. **Mirror**: A lens or a mirror: a strip of the diameter between two spherical surfaces, each bulging outward, flat or hollow by the sign of its radius, the centre thickness apart. As a mirror it reflects everything; as a lens it refracts by its index, with an anti-reflection coating and absorption if wanted.
3. **Fresnel lens**: A Fresnel lens: a lens whose curved surfaces are cut into zones from the axis to the rim, equal in width or in depth, each zone's arc starting again at the vertex plane, so a thin plate bends light as a thick lens would. The settings are the lens's, with the number of zones and their division; a flat surface stays flat.
4. **Fibre**: A fibre: a core of higher index inside a cladding, along a smooth path of Bézier segments through its nodes, with flat or round ends. A wave coupled into the core is guided along the path; the cladding can absorb stray light at its rim.
5. **Bragg reflector**: A Bragg reflector: pairs of layers of two indices stacked along the axis. It reflects strongly around the wavelength the layer thicknesses are tuned to, a quarter wave each, and passes others.
6. **GRIN lens**: A gradient-index lens: a rectangle whose index falls from the axis to the edge in a parabolic profile, so it focuses like a lens with flat faces.
7. **Zone plate**: A zone plate: Fresnel zones cut for a design frequency and a focal length, every second zone an absorbing block, the central zone open or, inverted, a block. It focuses by diffraction; an optional mount stops light passing outside the diameter.
8. **Diffuser**: A diffuser: a plate of glass or mirror whose front face is rough, the back flat. The roughness is a spread of ripples about a centre wavelength, their phases random from the project's seed; it scatters what passes or reflects.
9. **Interference filter**: An interference filter: a plate of glass or mirror with a stack of thin layers on its front, each with its own thickness and index. Waves reflected at the layers' boundaries interfere, so the stack reflects some wavelengths and passes others; a new filter is a quarter-wave stack for a wavelength of 16 pixels.
10. **Text label**: A text label: a line of text in a font, size and colour of your choice, shown over both pictures and, unless switched off, in exported videos and pictures. It is no optical element: the waves pass it as if it were not there.
11. **Laser gain medium**: A rectangle of glass that is an active medium with the gain medium preset: pumped, it amplifies waves near its emission line. See [Active medium](#active-medium).
12. **Non-linear material**: A rectangle of glass with a second-order non-linearity, which makes harmonics of the waves that pass it. See [Non-linear material](#non-linear-material).
13. **Fluorescent object**: A rectangle of glass that is an active medium with the fluorescent preset: it absorbs light above its emission line and glows after it was lit.
14. **Saturable absorber**: A rectangle of glass that is an active medium with the saturable absorber preset: it absorbs at its emission line until a little light bleaches it.
15. **Diffraction gratings**: The gratings, in a submenu of their own.
16. **Meta surfaces**: The meta surfaces, in a submenu of their own.
17. **Geometric shapes**: The shapes of glass or mirror, in a submenu of their own.
18. **Optical logic**: The gates, in a submenu of their own.

![menu-add-part-gratings](Assets/menu-add-part-gratings.svg)

The Diffraction gratings submenu.

1. **Simple 2D grating**: A simple 2D grating: a lattice of round dots, so many columns along the axis by so many rows across, each direction with its own spacing, nothing between them. The dots are mirror, or glass with an index; a wave passing the lattice is diffracted into the orders the spacings set. One column makes a line grating.
2. **Facetted grating**: A facetted grating: a plate of glass or mirror whose front face carries a periodic relief, a sawtooth, a square wave or a sinusoid repeated every pitch, the back flat. A diffuser of one wavelength: the pitch and the wavelength set the angles the orders leave at.
3. **Multi-slit**: A multi-slit: a plate cut through by a row of slits of one width, their centres evenly spaced, centred on the part's position. A new one is a double slit in a plate that absorbs, index 1, the absorption rising over 8 pixels from each face so that the plate reflects little; the plate can also be a mirror or glass. A wave passing it shows the slits' interference pattern.

![menu-add-part-metasurfaces](Assets/menu-add-part-metasurfaces.svg)

The Meta surfaces submenu.

1. **Meta lens**: A meta lens: a carrier plate with a sub-wavelength pattern on its front, a ridge of its own index in every cell, whose fill is computed from the target frequency and the focal length so the cells delay the wave as a lens would, zone by zone. Converging or diverging; the pattern's tops and the plate's back can carry an anti-reflection coating.
2. **Meta prism**: A meta prism: a carrier plate with a sub-wavelength pattern on its front whose cells delay the wave in a line across the face, so a wave arriving along the axis leaves turned by a set angle, as a blazed grating's first order. Cut for a target frequency; the pattern's tops and the plate's back can carry an anti-reflection coating.
3. **Meta axicon**: A meta axicon: a carrier plate with a sub-wavelength pattern on its front whose cells delay the wave in proportion to the distance from the axis, so the two halves of a wave arriving along the axis are turned toward it by a set angle and cross along a line behind the surface rather than at a point. Cut for a target frequency; the pattern's tops and the plate's back can carry an anti-reflection coating.

![menu-add-part-logic](Assets/menu-add-part-logic.svg)

The Optical logic submenu.

1. **XOR (Mach-Zehnder)**: An optical XOR gate: two input waveguides, a phase section putting the lower input a quarter period ahead, and a coupler whose upper output carries their difference. It lights when one input is lit, not both, for coherent inputs at the design frequency.
2. **AND**: An optical AND gate: the same coupler with the lower input a quarter period behind, so the upper output carries the sum. It is brightest with both inputs lit, about four times a single one; a passive linear gate has no truer AND.
3. **OR**: An optical OR gate: the same coupler with the lower input a twelfth of a period ahead, so the upper output carries half the power of either input and of both. It lights with one input or both.

![menu-add-part-shapes](Assets/menu-add-part-shapes.svg)

The Geometric shapes submenu: shapes of glass or mirror, each described under its own heading below.

1. **Polygon**: A regular polygon by its number of sides and side length. See [Polygon](#polygon).
2. **Rectangle**: A rectangle by length and width; linked, a square. See [Rectangle](#rectangle).
3. **Ellipse**: An ellipse by its two diameters; linked, a circle. See [Ellipse](#ellipse).
4. **Triangle**: A triangle, the base across the axis and the apex along it. See [Triangle](#triangle).
5. **Outline**: A closed shape through points you place and drag. See [Outline](#outline).

The four materials are ordinary rectangles, named after what they are: their form is the rectangle's, and the material can be changed there, or given to any other shape of glass.

### Settings every part shares

![properties-part-common](Assets/properties-part-common.svg)

Every part's form starts with the same six settings, here at the top of the rectangle's form; every part's figure below shows them too.

1. **Description of the kind**: The header shows or hides what this kind of part is; Space toggles it. Open or closed is one setting for every kind.
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: Horizontal position of the part's centre in canvas pixels.
5. **Y**: Vertical position of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen; 0 points the part's axis to the right, so the front of the part faces a source on the left.

Below Enabled, every part's form has one more setting:

- **Group**: The group the part belongs to, which it moves and turns with; (none) for no group. See [Groups](#groups).

### Glass and mirror settings

![properties-part-material](Assets/properties-part-material.svg)

A lens, a polygon, a rectangle, an ellipse, a triangle, an outline and a diffuser are made of glass or are a mirror, and share the material settings, here the Material section of the rectangle's form. The interference filter's plate has them too, with the coating on the back alone; the GRIN lens has the coating settings as well, and the fibre has its own.

7. **Mirror**: Makes the part a mirror instead of glass. The refractive index, the coating and the absorption are ignored then.
8. **Refractive index**: Refractive index of the glass, 1.00 to 2.55 in steps of 0.01.
9. **AR coating**: Thickness in pixels of the anti-reflection band just inside the outline; 0 for none. A quarter-wave layer is λ / (4 √n) pixels thick, λ being the wavelength the source form shows; a graded band is the better the thicker, from a wavelength on.
10. **Coating profile**: How the index runs through the band: a layer at √n, the quarter-wave idea, or a graded rise from the medium outside to the glass. A graded band reflects less than a layer once it is a wavelength thick or more, at any wavelength; a layer only at the wavelength it is cut for.
11. **Coat the front**: Puts the band on the front: the faces turned toward a source on the left, a lens's first surface. Clear it to leave them bare, as the inner faces of a cavity are.
12. **Coat the back**: Puts the band on the back: the faces turned away from a source on the left, a lens's second surface. Clear it to leave them bare.
13. **Coat the sides**: Puts the band on the sides: the faces that are neither front nor back, a lens's rim, a slab's narrow ends. Clear it to leave them bare.
14. **Absorption**: How strongly the part absorbs waves, 0 (not at all) to 255, as the scene image's blue channel. It rises from nothing at the outline over the absorption ramp, so a wave enters the part instead of being reflected. A mirror ignores it.
15. **Absorption ramp**: Depth in pixels over which the absorption rises from nothing at the outline to its full value; the longer, the less of a wave is reflected. A part thinner than twice the ramp reaches its full absorption in its middle.

### Dispersion

A lens, a polygon, a rectangle, an ellipse, a triangle, an outline and a diffuser of glass can be dispersive: their refractive index then depends on a wave's frequency, as a glass's does on the colour of light, so a prism spreads the frequencies apart and a lens focuses each at another distance. The settings are in the Material section, greyed until Dispersive is ticked; a mirror ignores them.

- **Dispersive**: Makes the glass dispersive.
- **Reference level**: The source frequency level, 1 to 255, at which the refractive index above holds.
- **Dispersion coefficient**: How much the refractive index changes over 100 source levels at the reference level. A positive coefficient is normal dispersion, as in every clear glass: the index rises with the frequency. A negative coefficient is anomalous dispersion, where the index falls with the frequency; that only happens inside an absorption line, so the part then absorbs waves near the reference level, the more the closer they are to it. The box keeps the index between 1.00 and 2.55 at every source level and offers only the coefficients that do.
- **Line width**: For anomalous dispersion, the width in source levels of the absorption line, 1 to 100. A narrower line absorbs less for the same coefficient, but the index changes as wanted over fewer levels.
- **Absorption per wavelength**: What the absorption line takes from a wave at the reference level over one wavelength in the part; 0 for normal dispersion.

### Non-linear material

A polygon, a rectangle, an ellipse, a triangle, an outline and a diffuser of glass can respond non-linearly: the glass then answers a strong wave not only in proportion to it but also with a share of its square or its cube, as a crystal does to the light of a laser. The settings are in the Material section; a mirror ignores them. The Add part menu's Non-linear material entry makes a rectangle of second order.

- **Nonlinearity**: None; second order (χ²); or third order (χ³).
- **Nonlinear coefficient**: The strength of the response, 0 to 5 for second order and 0 to 20 for third order. A new non-linear part has 0.2.

What the two orders do:

- **Second order (χ²)**: A wave at frequency f makes a wave at 2f, the second harmonic, and from there 3f, 4f and higher, each weaker than the one before. Two waves at f₁ and f₂ make their sum f₁ + f₂ and their difference f₁ − f₂ as well. The new waves leave the material in the direction of the wave that made them.
- **Third order (χ³)**: The refractive index rises with the intensity, the Kerr effect: a strong beam slows itself where it is brightest, so it can focus itself, and a pulse changes its own frequencies as it passes (self-phase modulation). A third harmonic is made as well.

How much is made depends on three things. The field: the second harmonic grows with the square of the amplitude, so twice the source's amplitude gives four times the harmonic; a weak wave passes almost as through plain glass. The path: the harmonic grows along the material for as long as it keeps in step with the wave that makes it. And the coefficient, up to where the response saturates: at strong fields a second-order material stops growing, the sooner the higher the coefficient, so a larger coefficient is not always more harmonic.

To see the harmonics, put a point probe of the field behind the material, set its graph to Spectrum and raise its maximum frequency above twice the source's (see [Spectrum graphs](#spectrum-graphs)); the example 7.4, Non-linear crystal, does that for a source at frequency 50. Each harmonic has a shorter wavelength than the one before, and at a wavelength of a few pixels the grid carries a wave less faithfully, so a source at a low frequency, such as 50 (a wavelength of 32 pixels), leaves room for several harmonics.

### Active medium

A polygon, a rectangle, an ellipse, a triangle and an outline of glass can be an active medium: a material of emitters that light can raise to an upper level and that give the energy back as light. One model covers a laser's gain medium, a fluorescent dye, a saturable absorber and a dye that bleaches. The emitters have three states: on the ground, on the upper level, and in a dark state that neither absorbs nor emits. A pump raises emitters from the ground; waves in the absorption band raise them too, which is optical pumping. From the upper level they fall back by themselves over their lifetime, emitting with the quantum efficiency, and a share of them goes to the dark state instead, from which they return slowly. Where more emitters are up than down, waves near the emission line are amplified; a strong wave drains the upper level and the gain falls. The settings are at the end of the Material section and are greyed until Active medium is ticked; a mirror ignores them.

- **Active medium**: Makes the glass an active medium.
- **Preset**: Sets every setting below but the emission centre at once, for a common kind of medium, the absorption band placed relative to the emission centre. Gain medium is a pumped laser medium, a new part's settings. Fluorescent is an unpumped dye that absorbs above its emission line and glows after it was lit. Saturable absorber absorbs at the emission line, bleaches under a little light and recovers quickly without glowing. Bleaching fluorophore is the fluorescent dye that also goes dark under light and recovers slowly. The box shows the preset the settings match, and Custom when they match none.
- **Emission centre**: The source frequency level at the middle of the emission line, the band the medium amplifies and glows in.
- **Emission bandwidth**: The width of the emission line in levels, where the gain has fallen to half its value at the centre.
- **Gain at full inversion**: By how much a weak wave at the line's centre grows over 100 pixels with every emitter on the upper level: 2 doubles its amplitude, 1 is no emission line. The actual gain follows from how many emitters are up.
- **Level scheme**: Where the emission line ends. Four-level: on a level that empties at once, so the medium without pump is transparent at the line and any pump makes it amplify. Three-level: on the ground, so the medium without pump absorbs at the line and amplifies only once the pump rate times the lifetime exceeds 1.
- **Pump rate**: The share of the emitters on the ground the pump raises to the upper level each step; 0 for a medium that only light excites.
- **Lifetime**: How long, in steps, an emitter stays on the upper level before it decays by itself. After a wave has drained the medium, it recovers at the pump rate plus one over the lifetime.
- **Saturation level**: The intensity, as the intensity picture shows it at an intensity scale of 1, at which a steady wave halves the number of emitters up, and so the gain.
- **Spontaneous emission**: The strength of the weak random light the emitters on the upper level send out, from which a laser starts and which is the glow of a fluorescent medium; 0 makes a pure amplifier. It follows the project's random seed. The glow fades with the lifetime once the light that raised the emitters has gone. In a medium of a higher index than its surroundings, much of the glow is held in by total reflection at the faces and lingers after the emitters have decayed; a medium of the surroundings' index lets it out.
- **Quantum efficiency**: The share of the decays from the upper level that emit light, 0 to 1: high for a fluorescent dye, 0 for an absorber that turns light into heat.
- **Absorption band centre**: The source frequency level at the middle of the band in which the emitters on the ground absorb, raising themselves to the upper level. A dye absorbs at higher frequencies than it emits.
- **Absorption bandwidth**: The width of the absorption band in levels.
- **Band absorption**: By how much a weak wave at the band's centre is weakened over 100 pixels with every emitter on the ground: 2 halves its amplitude, 1 is no absorption band.
- **Bleaching level**: The intensity at which a steady wave in the absorption band raises enough emitters to halve the band's absorption: the medium bleaches. Low values make a saturable absorber.
- **Bleaching yield**: The share of the decays from the upper level that go to the dark state instead of the ground, 0 to 1. Light that keeps raising the emitters piles them up there, and the band and the glow fade: reversible photobleaching. 0 is no dark state.
- **Dark-state lifetime**: How long, in steps, an emitter stays in the dark state before it returns to the ground: how slowly a bleached medium recovers.
- **Inversion without light**: The share of emitters up less the share on the level the line ends on, where the medium settles without light and where every run starts; below 0 the medium absorbs at the emission line. A read-out.
- **Gain without light**: The growth of a weak wave over 100 pixels at the line's centre in the medium without light; below 1 it absorbs. A read-out.

#### Which settings matter

Every setting above plays a part, but for each kind of medium a few decide what it does. Start from its preset, or its entry in the Add part menu, and change those first; the box then shows Custom.

A **laser gain medium** amplifies the waves of its emission line, and between two reflectors it lases.

- **Emission centre**: Sets the laser's frequency. Give the sources, filters and reflectors of the cavity the same frequency; a Bragg reflector or an interference filter is cut for one wavelength.
- **Gain at full inversion** and the length of the medium: Together they set how much a wave grows in one pass. A laser starts when the gain of a round trip, there and back through the medium, is more than what the reflectors and the losses take; a longer medium or a higher gain gets there sooner, a partial reflector that lets more out needs more.
- **Pump rate** and **Lifetime**: Their product decides how many emitters are up without light: at 10, the gain medium preset's 0.01 times 1000, ten in eleven. Inversion without light and Gain without light show the result. The lifetime is also the medium's memory: after a pulse has drained it, it takes about a lifetime, or less with a strong pump, to recover.
- **Saturation level**: How bright the light inside may get before it takes the gain away. A lower level makes the laser settle at a lower intensity and more quickly.
- **Spontaneous emission**: The seed a laser starts from. Without it a cavity stays dark until a source puts light in; more of it starts the laser sooner but adds noise to its beam.
- **Level scheme**: Four-level, as most lasers, is simplest. A three-level medium absorbs its own line until the pump has raised more than half of the emitters, so it needs a pump rate times lifetime above 1 before it gains at all.

A **fluorescent material** takes in light in its absorption band and gives it out again later, at the lower frequencies of its emission line.

- **Absorption band centre** and **Emission centre**: The colour it is lit with and the colour it glows in. Keep the band above the emission line, as in a real dye, and light it with a source in the band; the fluorescent preset places the band 20 levels above the line.
- **Band absorption** and **Absorption bandwidth**: How much of the exciting light the material takes in, and from how wide a range of frequencies. A thick or strongly absorbing piece takes the light in near its front face.
- **Lifetime**: How long the glow lasts after the exciting light has gone: it fades by a factor e every lifetime. This is what a time-resolved measurement finds, as in the example 7.7.
- **Quantum efficiency** and **Spontaneous emission**: How much of the absorbed energy comes out as light, and how bright the glow is. The glow is weak beside the light that causes it, a few percent at best, so a probe with a logarithmic value axis shows it best.
- **Bleaching yield** and **Dark-state lifetime**: Leave the yield at 0 for a dye that does not fade. The bleaching fluorophore preset gives it a yield, so a dye under steady light grows dimmer and recovers over the dark-state lifetime once the light is off.

A **saturable absorber** absorbs at its line until the light is bright enough to bleach it, and then lets the light through.

- **Absorption band centre**: Put it on the frequency to be absorbed; the saturable absorber preset puts it on the emission centre, so in a laser cavity it sits on the laser's line.
- **Band absorption** and the length of the absorber: How much it holds back while dark. In a laser it must hold back enough to keep the laser from starting while the pump fills the gain medium.
- **Bleaching level**: The intensity at which it gives way. For a passive Q-switch it must bleach at a lower intensity than the gain medium saturates at (the preset's 0.002 against the gain medium's 0.01), so the growing light opens the absorber before it drains the gain.
- **Lifetime**: How fast it closes again once the light is gone. For a Q-switch it must recover faster than the gain medium, as the preset's 300 steps against 1000, so it is closed again while the pump refills the gain medium for the next pulse.
- **Quantum efficiency** and **Spontaneous emission**: Both 0 in the preset: the absorber turns the light into heat and gives none of it back.

The examples under Lasers and active media show each of these at work: 7.1 a laser that starts by itself, 7.2 and 7.3 a saturable absorber in a cavity and in a beam, 7.7 and 7.8 a fluorescent dye in time and in frequency.

### Lens

![properties-lens](Assets/properties-lens.svg)

A lens or a mirror: a strip of the diameter between two spherical surfaces, each bulging outward, flat or hollow by the sign of its radius, the centre thickness apart. As a mirror it reflects everything; as a lens it refracts by its index, with an anti-reflection coating and absorption if wanted. Ticking Mirror renames a part called Lens to Mirror, and back. On the pictures, a selected lens shows a handle on each surface: drag it along the axis to curve the surface, outward bulges, inward flattens and then hollows it, while the rim stays. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Diameter**: Extent across the axis in pixels.
8. **Centre thickness**: Distance between the two surfaces on the axis in pixels.
9. **R1**: Radius of the first surface in pixels: positive bulges outward, negative is concave, 0 is flat. A radius too curved for the diameter and the centre thickness is raised to the smallest that fits.
10. **Conic R1**: The conic constant of the first surface: 0 a sphere, −1 a parabola, below −1 a hyperbola, between −1 and 0 a prolate ellipse, above 0 an oblate ellipse. R1 is its curvature at the vertex; a flat surface stays flat.
11. **R2**: Radius of the second surface in pixels: negative bulges outward, positive is concave, 0 is flat. A radius too curved for the diameter and the centre thickness is raised to the smallest that fits.
12. **Conic R2**: The conic constant of the second surface: 0 a sphere, −1 a parabola, below −1 a hyperbola, between −1 and 0 a prolate ellipse, above 0 an oblate ellipse. R2 is its curvature at the vertex; a flat surface stays flat.
13. **Edge thickness**: Thickness at the rim: the centre thickness less what the convex surfaces take, plus what the concave ones add; 0 when the surfaces meet at the rim. A read-out.

### Fresnel lens

![properties-fresnel-lens](Assets/properties-fresnel-lens.svg)

A Fresnel lens: a lens whose curved surfaces are cut into zones from the axis to the rim, each zone's arc starting again at the vertex plane, so a thin plate bends light as a thick lens would. The settings are the lens's, with the number of zones and how they are divided; a flat surface stays flat. A new Fresnel lens is 500 pixels across with radii of 1500 on a plate 20 pixels thick. The deepest zone is the one the centre thickness must hold: a radius too curved for the plate is raised until that zone's sags fit, where a whole lens would need a far flatter one; the edge thickness is what the deepest zone leaves at the rim. There is no Concave box: a negative radius hollows a surface, as on the lens. On the pictures the surface handles and the size grip work as the lens's, the vertex handle setting the deepest zone's depth. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Diameter**: Extent across the axis in pixels.
8. **Centre thickness**: Distance between the two surfaces on the axis in pixels: the plate.
9. **R1**: Radius of the first surface in pixels: positive bulges outward, negative is concave, 0 is flat. A radius too curved for the diameter and the centre thickness is raised to the smallest whose zones fit.
10. **Conic R1**: The conic constant of the first surface: 0 a sphere, −1 a parabola, below −1 a hyperbola, between −1 and 0 a prolate ellipse, above 0 an oblate ellipse. R1 is its curvature at the vertex; a flat surface stays flat.
11. **R2**: Radius of the second surface in pixels: negative bulges outward, positive is concave, 0 is flat.
12. **Conic R2**: The conic constant of the second surface: 0 a sphere, −1 a parabola, below −1 a hyperbola, between −1 and 0 a prolate ellipse, above 0 an oblate ellipse. R2 is its curvature at the vertex; a flat surface stays flat.
13. **Zones**: Number of zones each curved surface is cut into, from the axis to the rim. At each zone's inner edge the arc starts again at the vertex plane, so the plate stays thin; 1 is a plain lens.
14. **Zone division**: How the zones are divided: equal in width, the outer zone the deepest; or equal in depth, each zone cut to the same depth and the zones narrowing outward, as the elements of a lighthouse lens are.
15. **Edge thickness**: Thickness at the rim: the centre thickness less the deepest zone's sag on each convex surface, plus what a concave one adds. A read-out.

### Polygon

![properties-polygon](Assets/properties-polygon.svg)

A regular polygon of glass or mirror, by its number of sides and the side length. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Side length**: Length of each side in pixels.
8. **Number of sides**: 3 to 64.

### Rectangle

![properties-rectangle](Assets/properties-rectangle.svg)

A rectangle of glass or mirror, by length and width; linked, a square. A flat mirror is a long, narrow one. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Length**: Extent along the axis in pixels.
8. **Width**: Extent across the axis in pixels.
9. **Linked**: The chain between Length and Width keeps the width equal to the length: a square.

### Ellipse

![properties-ellipse](Assets/properties-ellipse.svg)

An ellipse of glass or mirror, by the length and width of its box; linked, a circle. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Length**: Diameter along the axis in pixels.
8. **Width**: Diameter across the axis in pixels.
9. **Linked**: The chain between Length and Width keeps the width equal to the length: a circle.

### Triangle

![properties-triangle](Assets/properties-triangle.svg)

A triangle of glass or mirror: the base across the axis, the apex along it, the base angles set by a preset or by hand. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Base**: Length of the base in pixels; the base lies across the axis, toward a source on the left.
8. **Type**: Equilateral, right isosceles (the 45° prism), 30-60-90, isosceles with one typed angle, or custom with both typed.
9. **Angle A**: Base angle at the first end of the base, in degrees. Typed for the isosceles and custom types; the presets fix it.
10. **Angle B**: Base angle at the second end of the base, in degrees. Typed for the custom type; the others fix it.
11. **Apex angle**: The angle at the apex: 180° minus the two base angles. A read-out.

### Outline

![properties-outline](Assets/properties-outline.svg)

A free outline of glass or mirror: a closed shape through the points you place and drag; fewer than three paint nothing. On the pictures, a selected outline shows a handle on each point: drag it, or move it with the arrow keys. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: A point's position relative to the part's centre in canvas pixels, before rotation, with its Y beside it.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **A point: X, Y, remove**: Remove this point
8. **Add a point**: Appends a point after the last one.

### Fibre

![properties-fibre](Assets/properties-fibre.svg)

A fibre: a core of higher index inside a cladding, along a smooth path of Bézier segments through its nodes, with flat or round ends. A wave coupled into the core is guided along the path; the cladding can absorb stray light at its rim. On the pictures, a selected fibre shows its nodes and their handles: drag a node to move it with its handles, drag a handle to shape the segment arriving at or leaving the node.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Ends**: How the two ends are cut: flat, straight across the path like a cleaved fibre, or rounded with the outer radius. The AR coating follows a flat end face.
3. **Node**: The second node.
4. **In**: Its in-handle.
5. **Out**: Its out-handle.
6. **Node**: The second node.
7. **In**: Its in-handle.
8. **Out**: Its out-handle.
9. **Core index**: Refractive index of the core, 1.00 to 2.55 in steps of 0.01.
10. **Core diameter**: Diameter of the core in pixels.
11. **Cladding index**: Refractive index of the cladding, 1.00 to 2.55 in steps of 0.01. Below the core's index, the fibre guides.
12. **Cladding thickness**: Thickness of the cladding around the core in pixels; 0 for a bare core.
13. **Cladding absorption**: Peak absorption of the cladding's absorbing band, 0 (not at all) to 255, as the scene image's blue channel: a hump in the outer part of the cladding, rising over the band width from nothing, peaking, and falling to nothing at the outer edge, so the guided wave's tail stays untouched and stray light is absorbed from either side. Nothing on a bare core.
14. **Absorption band**: Half the absorbing band's width in pixels: the absorption rises over this many pixels to its peak and falls over as many to the outer edge. A band wider than the cladding is squeezed into it.
15. **AR coating**: Thickness in pixels of the anti-reflection band just inside the outer boundary and the end faces; 0 for none. A quarter-wave layer is λ / (4 √n) pixels thick, λ being the wavelength the source form shows; a graded band is the better the thicker, from a wavelength on.
16. **Coating profile**: As for the glass parts: a layer at √n, or a graded rise from the medium outside to the glass.
17. **Per node: smooth, remove**: Remove this node
18. **Add a node**: Appends a node beyond the last one, continuing the path.

### Bragg reflector

![properties-bragg-reflector](Assets/properties-bragg-reflector.svg)

A Bragg reflector: pairs of layers of two indices stacked along the axis. It reflects strongly around the wavelength the layer thicknesses are tuned to, a quarter wave each, and passes others.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Width**: Extent of the stack across the axis in pixels.
8. **Layer pairs**: Number of layer pairs, 1 to 200.
9. **Thickness 1**: Thickness of the first layer of each pair in pixels. A quarter-wave layer is λ / (4 n) pixels thick.
10. **Index 1**: Refractive index of the first layer of each pair, 1.00 to 2.55 in steps of 0.01.
11. **Thickness 2**: Thickness of the second layer of each pair in pixels. A quarter-wave layer is λ / (4 n) pixels thick.
12. **Index 2**: Refractive index of the second layer of each pair, 1.00 to 2.55 in steps of 0.01.

### GRIN lens

![properties-grin-lens](Assets/properties-grin-lens.svg)

A gradient-index lens: a rectangle whose index falls from the axis to the edge in a parabolic profile, so it focuses like a lens with flat faces.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Length**: Extent along the axis in pixels.
8. **Diameter**: Extent across the axis in pixels.
9. **Centre index**: Refractive index on the axis, 1.00 to 2.55 in steps of 0.01.
10. **Edge index**: Refractive index at the edge, 1.00 to 2.55 in steps of 0.01. The profile between the axis and the edge is parabolic.
11. **AR coating**: The anti-reflection band just inside the outline, as for the glass parts; 0 for none.
12. **Coating profile**: A layer at √n, or a graded rise.

### Zone plate

![properties-zone-plate](Assets/properties-zone-plate.svg)

A zone plate: Fresnel zones cut for a design frequency and a focal length, every second zone an absorbing block, the central zone open or, inverted, a block. It focuses by diffraction; an optional mount stops light passing outside the diameter.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Diameter**: Extent across the axis in pixels; the zones fill it.
8. **Thickness**: Extent along the axis in pixels: the depth of the blocks. It should leave room for the anti-reflection rise on both faces.
9. **Anti-reflection**: Depth in pixels over which a block's absorption rises from nothing at its faces to its full strength, so the blocks reflect little; at most half the thickness takes effect.
10. **Mount width**: Width in pixels of the absorbing mount on either side, beyond the diameter.
11. **Number of zones**: The zones the plate gets within its diameter. A read-out.
12. **Outermost zone**: The width of the outermost whole zone, which the grid must resolve: a few pixels at least. A read-out.

### Diffuser

![properties-diffuser](Assets/properties-diffuser.svg)

A diffuser: a plate of glass or mirror whose front face is rough, the back flat. The roughness is a spread of ripples about a centre wavelength, their phases random from the project's seed; it scatters what passes or reflects. Coat the front puts the anti-reflection band on the rough face, Coat the back on the flat one, at any angle; a new diffuser coats the back alone. The roughness is worked out again only when a roughness setting, the width, the name or the project's seed changes, so the same project always gives the same face. On the pictures, a selected diffuser shows a grip on its back corner that sets the length and the width. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Length**: Extent along the axis in pixels: the plate's thickness at the mean of its rough face.
8. **Width**: Extent across the axis in pixels: the width of the rough face.
9. **Centre wavelength**: The spatial wavelength in pixels at the middle of the roughness's spectrum: the ripple along the face that has the full amplitude. Two pixels at least.
10. **Amplitude**: The amplitude in pixels of the ripple at the centre wavelength. The other wavelengths of the spread get less, by their distance from the centre, and the face carries the sum of them all; 0 makes the face flat.
11. **Sigma**: The spread of the roughness's wavelengths about the centre wavelength, in pixels: a wavelength gets the amplitude times the bell e^(−(λ − centre)² / 2σ²). 0 leaves the centre wavelength alone, a single regular ripple; the larger, the more wavelengths join in and the less regular the face.
12. **Profile height**: The rough face from its highest point to its lowest: what the ripples add up to. A read-out.
13. **Ripples**: How many wavelengths make up the roughness: one at sigma 0, thirteen otherwise, those below two pixels left out. A read-out.

### Interference filter

![properties-interference-filter](Assets/properties-interference-filter.svg)

An interference filter: a plate of glass or mirror with a stack of thin layers on its front, each with its own thickness and index. Waves reflected at the layers' boundaries interfere, so the stack reflects some wavelengths and passes others; a new filter is a quarter-wave stack for a wavelength of 16 pixels in the usual design, beginning and ending with the high index: from the outside in, five pairs of a layer of index 2.00, 2.00 pixels thick, and one of 1.50, 2.67 pixels thick, then one more layer of 2.00 on the plate, eleven layers that reflect most of a wave at that wavelength. The layers lie on the plate's front, outside it, so the plate keeps its length and the filter grows by the stack; the first layer in the list is the outermost, the one a wave from the left meets first. Ticking Mirror makes the plate a mirror and leaves the layers glass in front of it: a coated mirror. The plate's anti-reflection band can lie only on its back, the face away from the layers. On the pictures, a selected filter shows a grip on the plate's back corner that sets the length and the width.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Length**: Extent of the plate along the axis in pixels, without the layers, which lie on its front.
8. **Width**: Extent across the axis in pixels, of the plate and the layers alike.
9. **Stack thickness**: The layers' thicknesses added up: how far the stack stands out of the plate's front. A read-out.
10. **Add a layer**: Appends a copy of the last layer, so a stack of alternating layers grows by copying and changing.
11. **Remove all**: Removes every layer at once, to build another stack from nothing; Undo (Ctrl+Z) brings them back.

### Simple 2D grating

![properties-simple-grating](Assets/properties-simple-grating.svg)

A simple 2D grating: a lattice of round dots, so many columns along the axis by so many rows across, each direction with its own spacing, nothing between them. The dots are mirror, or glass with an index; a wave passing the lattice is diffracted into the orders the spacings set. One column makes a line grating. A new grating is one column of 31 mirror dots, 16 pixels apart and 2 pixels across: a line grating across the axis, which a wave from the left meets. Odd counts keep the middle dot on the part's position, even counts put the position between two dots. The dots have no anti-reflection coating.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Columns**: Number of dots along the axis; one column is a line grating across the axis.
8. **Rows**: Number of dots across the axis.
9. **Column spacing**: Distance between neighbouring columns in pixels: the grating's period along the axis.
10. **Row spacing**: Distance between neighbouring rows in pixels: the grating's period across the axis.
11. **Dot diameter**: Diameter of each dot in pixels, at most half the smaller spacing; the box stops there. A dot of 2 pixels covers a square of 2 × 2 pixels; a mirror dot under 2 pixels covers no pixel centre and paints nothing.

### Facetted grating

![properties-facetted-grating](Assets/properties-facetted-grating.svg)

A facetted grating: a plate of glass or mirror whose front face carries a periodic relief, a sawtooth, a square wave or a sinusoid repeated every pitch, the back flat. A diffuser of one wavelength: the pitch and the wavelength set the angles the orders leave at. The anti-reflection coating can lie only on the flat back. On the pictures, a selected grating shows a grip on its back corner that sets the length and the width. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings), with the coating on the back alone.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Length**: Extent along the axis in pixels: the plate's thickness at the mean of its facetted face.
8. **Width**: Extent across the axis in pixels: the width of the facetted face.
9. **Pattern**: The facets' shape over each pitch: a sawtooth, a ramp then a step; a square wave, a crest and a trough of half a pitch each; or a sinusoid.
10. **Pitch**: The period of the facets across the face in pixels: the grating's pitch, which with the wavelength sets the diffraction angles. Two pixels at least.
11. **Amplitude**: The relief's height either side of the mean face in pixels: the facets run from this far out to this far in, twice it from crest to trough. 0 makes the face flat.

### Multi-slit

![properties-multi-slit](Assets/properties-multi-slit.svg)

The form of a multi-slit.

A multi-slit: a plate cut through by a row of slits of one width, their centres evenly spaced, centred on the part's position. A new one is a double slit in a plate that absorbs, of index 1, the absorption rising over 8 pixels from each face so that the plate reflects little; the plate can also be a mirror or glass. A wave passing it shows the slits' interference pattern: bright orders where d sin θ = m λ, d the slit spacing. Its form has the shared settings, the plate's size, the slits and the glass and mirror settings without the coating.

- **Thickness**: The plate's thickness along the axis in pixels.
- **Width**: The plate's extent across the axis in pixels. A slit reaching past an edge cuts the plate off there.
- **Slits**: Number of slits. Two make a double slit; an odd count keeps the middle slit on the part's position, an even one straddles it.
- **Slit width**: Width of each slit across the axis in pixels, at most the spacing less a pixel.
- **Slit spacing**: Distance between the centres of neighbouring slits in pixels: the period of the slits, d in d sin θ = m λ.

### Meta lens

![properties-meta-lens](Assets/properties-meta-lens.svg)

A meta lens: a carrier plate with a sub-wavelength pattern on its front, a ridge of its own index in every cell, whose fill is computed from the target frequency and the focal length so the cells delay the wave as a lens would, zone by zone. The wave sees each cell as a mean index between the plate's surroundings and the ridge's, the more of the cell the ridge fills, the higher; a converging lens fills the cells most at the centre and less outward within each zone, where the fill starts over, a diverging one the other way. A new meta lens is cut for a wavelength of 32 pixels with a focal length of 500, cells of 4 pixels and ridges 32 pixels high of index 2.00: just the height a full turn of phase needs, which the form shows. The anti-reflection coating can lie on the ridges' tops (the front) and the plate's back. On the pictures, a selected meta lens shows a grip on the plate's back corner that sets the length and the width. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings), without the sides.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Length**: Thickness of the carrier plate along the axis in pixels; the pattern stands on its front, outside it.
8. **Width**: Width of the plate and its pattern across the axis in pixels.
9. **Target frequency**: The source frequency the lens is designed for, on the same scale as a source's frequency. The cells' fill follows from the wavelength it gives, so the lens focuses this frequency at the focal length; other frequencies focus elsewhere.
10. **Wavelength**: The wavelength the target frequency gives in a medium of index 1. A read-out.
11. **Focal length**: Distance in pixels from the lens to its focus, for a plane wave arriving along the axis; a diverging lens spreads the wave as if from a focus that far behind it.
12. **Lens type**: Converging, the fill greatest at the centre and falling outward within each zone; or diverging, the fill growing outward.
13. **Zones**: The zones from the centre to the rim, each a full turn of phase. A read-out.
14. **Pattern index**: Refractive index of the ridges, usually above the plate's. The higher, the lower the pattern can be.
15. **Pitch**: The width of a cell of the pattern in pixels, one ridge per cell. Well below the wavelength, so the wave sees each cell as a mean index rather than diffracting at it.
16. **Height**: The height of the ridges in front of the plate in pixels. A full turn of phase takes the wavelength over the pattern index less one; a lower pattern cannot delay enough.
17. **Full-turn height**: The height at which a filled cell delays by a whole turn. A read-out.

### Meta prism

![properties-meta-prism](Assets/properties-meta-prism.svg)

A meta prism: a carrier plate with a sub-wavelength pattern on its front whose cells delay the wave in a line across the face, so a wave arriving along the axis leaves turned by a set angle, as a blazed grating's first order. The fill of the cells climbs across each zone and starts over at the next; a zone is a full turn of phase, the wavelength over the sine of the angle wide, and must stay a few cells wide, so steep angles need fine cells. A new meta prism is cut for a wavelength of 32 pixels and turns the wave by 20°, with cells of 4 pixels and ridges 32 pixels high of index 2.00. The anti-reflection coating can lie on the ridges' tops and the plate's back. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings), without the sides.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Length**: Thickness of the carrier plate along the axis in pixels; the pattern stands on its front, outside it.
8. **Width**: Width of the plate and its pattern across the axis in pixels.
9. **Target frequency**: The source frequency the prism is designed for, on the same scale as a source's frequency; the wavelength it gives sets the cells' fill. Another frequency is turned by another angle.
10. **Wavelength**: The wavelength the target frequency gives in a medium of index 1. A read-out.
11. **Deflection**: The angle in degrees by which a wave arriving along the axis is turned, counter-clockwise on the screen for a positive angle; 0 turns nothing.
12. **Zone width**: The width of a zone across the face, a full turn of phase. A read-out.
13. **Zones**: How many zones fit across the face. A read-out.
14. **Pattern index**: Refractive index of the ridges, 1.00 to 2.55 in steps of 0.01, usually above the plate's. The higher, the lower the pattern can be.
15. **Pitch**: The width of a cell of the pattern across the face in pixels, one ridge per cell. Well below the wavelength, so the wave sees each cell as a mean index rather than diffracting at it.
16. **Height**: The height of the ridges in front of the plate in pixels. A full turn of phase, which the zones need, takes a height of the wavelength over the pattern index less one; a lower pattern cannot delay enough and its fill saturates.
17. **Full-turn height**: The pattern height at which a filled cell delays by a whole turn, the wavelength over the pattern index less one; a lower pattern saturates

### Meta axicon

![properties-meta-axicon](Assets/properties-meta-axicon.svg)

A meta axicon: a carrier plate with a sub-wavelength pattern on its front whose cells delay the wave in proportion to the distance from the axis, so the two halves of a wave arriving along the axis are turned toward it by a set angle and cross along a line behind the surface rather than at a point: a long, narrow focus that keeps its shape over its length. The fill is greatest on the axis and falls outward within each zone, as a converging lens's, but at an even pace. A new meta axicon is cut for a wavelength of 32 pixels with a cone angle of 10°, cells of 4 pixels and ridges 32 pixels high of index 2.00. The Material section, closed in this figure, holds the [glass and mirror settings](#glass-and-mirror-settings), without the sides.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Name**: Name shown in the project tree and on the canvas.
3. **Group**: The group the part belongs to: it moves and turns with the group. (none) for no group.
4. **X**: X of the part's centre in canvas pixels.
5. **Y**: Y of the part's centre in canvas pixels.
6. **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen. 0 points the part's axis to the right.
7. **Length**: Thickness of the carrier plate along the axis in pixels; the pattern stands on its front, outside it.
8. **Width**: Width of the plate and its pattern across the axis in pixels.
9. **Target frequency**: The source frequency the axicon is designed for; the wavelength it gives sets the cells' fill.
10. **Wavelength**: The wavelength the target frequency gives in a medium of index 1. A read-out.
11. **Cone angle**: The angle in degrees by which each half of the wave is turned toward the axis. The steeper, the shorter the line of focus and the narrower the zones.
12. **Line of focus**: How far behind the surface the line of focus reaches: half the width over the tangent of the cone angle. A read-out.
13. **Zone width**: The width of a zone across the face, a full turn of phase. A read-out.
14. **Zones**: How many zones fit from the centre to the rim. A read-out.
15. **Pattern index**: Refractive index of the ridges, 1.00 to 2.55 in steps of 0.01, usually above the plate's. The higher, the lower the pattern can be.
16. **Pitch**: The width of a cell of the pattern across the face in pixels, one ridge per cell. Well below the wavelength, so the wave sees each cell as a mean index rather than diffracting at it.
17. **Height**: The height of the ridges in front of the plate in pixels. A full turn of phase, which the zones need, takes a height of the wavelength over the pattern index less one; a lower pattern cannot delay enough and its fill saturates.
18. **Full-turn height**: The pattern height at which a filled cell delays by a whole turn, the wavelength over the pattern index less one; a lower pattern saturates

### XOR gate

![properties-xor-gate](Assets/properties-xor-gate.svg)

An optical XOR gate: two input waveguides, a phase section putting the lower input a quarter period ahead, and a coupler whose upper output carries their difference. It lights when one input is lit, not both, for coherent inputs at the design frequency. Feed the inputs with equal waves, the same frequency, amplitude and phase; a missing wave is a logical 0. The outputs line up with the inputs of a gate placed after it, so gates can be chained, as in the example XOR AND OR logic.

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Design frequency**: The source frequency the gate is designed for, on the same scale as a source's frequency: the frequency of the sources that drive it. The wavelength, and from it the core width, the coupler and the phase section, follow from it, so the gate works at this frequency only.
3. **Wavelength**: The wavelength the design frequency gives in a medium of index 1, with the simulation's source frequency scale. A read-out.
4. **Port spacing**: Distance between the two inputs, and between the two outputs, in pixels. A value below what the design needs to keep the arms apart is raised to it, and the box shows the spacing used.
5. **Upper output**: Where the upper output's light leaves, in canvas pixels.
6. **Lower output**: Where the lower output's light leaves.
7. **Core width**: The layout, computed from the design wavelength and the indices with the simulator's own wave equation: the width of the cores.
8. **Coupler gap**: The gap between the arms in the coupler.
9. **Coupler length**: The length of the coupler.
10. **Total length**: The length of the whole gate along its axis.
11. **Core index**: Refractive index of the waveguide cores, 1.00 to 2.55 in steps of 0.01. It must be above the cladding's; the larger the difference, the narrower the cores and the tighter the bends.
12. **Cladding index**: Refractive index of the cladding around the cores, 1.00 to 2.55 in steps of 0.01.
13. **AR coating**: Thickness in pixels of the anti-reflection band at the ends ticked below, with the index √n of the core and of the cladding; 0 for none. A quarter-wave band, the least reflecting, is λ / (4 √n) pixels thick; the form shows it for the core.
14. **Quarter-wave coating**: The thickness of the least reflecting coating on the core, λ / (4 √n). A read-out.

### AND gate

![properties-and-gate](Assets/properties-and-gate.svg)

An optical AND gate: the same coupler with the lower input a quarter period behind, so the upper output carries the sum. It is brightest with both inputs lit, about four times a single one; a passive linear gate has no truer AND. Its form is the XOR gate's; see [XOR gate](#xor-gate).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Design frequency**: The source frequency the gate is designed for, on the same scale as a source's frequency: the frequency of the sources that drive it. The wavelength, and from it the core width, the coupler and the phase section, follow from it, so the gate works at this frequency only.
3. **Wavelength**: The wavelength the design frequency gives in a medium of index 1, with the simulation's source frequency scale
4. **Port spacing**: Distance between the two inputs, and between the two outputs, in pixels. A value below what the design needs to keep the arms apart is raised to it, and the box shows the spacing used.
5. **Upper output**: Let the upper output's light leave the gate. Switched off, an absorber with a soft rise takes it in the last stretch of the arm.
6. **Lower output**: Let the lower output's light leave the gate. Switched off, an absorber with a soft rise takes it in the last stretch of the arm.
7. **Core width**: 
8. **Coupler gap**: 
9. **Coupler length**: 
10. **Total length**: 
11. **Input A**: 
12. **Input B**: 
13. **Upper output**: 
14. **Lower output**: 
15. **Core index**: Refractive index of the waveguide cores, 1.00 to 2.55 in steps of 0.01. It must be above the cladding's; the larger the difference, the narrower the cores and the tighter the bends.
16. **Cladding index**: Refractive index of the cladding around the cores, 1.00 to 2.55 in steps of 0.01.
17. **AR coating**: Thickness in pixels of the anti-reflection band at the ends ticked below, with the index √n of the core and of the cladding; 0 for none. A quarter-wave band, the least reflecting, is λ / (4 √n) pixels thick; the form shows it for the core.
18. **Quarter-wave coating**: The thickness of the least reflecting coating on the core, λ / (4 √n)

### OR gate

![properties-or-gate](Assets/properties-or-gate.svg)

An optical OR gate: the same coupler with the lower input a twelfth of a period ahead, so the upper output carries half the power of either input and of both. It lights with one input or both. Its form is the XOR gate's; see [XOR gate](#xor-gate).

1. **Description of the kind, opened and closed with Space; one setting for every kind**: Show or hide what this kind of part is
2. **Design frequency**: The source frequency the gate is designed for, on the same scale as a source's frequency: the frequency of the sources that drive it. The wavelength, and from it the core width, the coupler and the phase section, follow from it, so the gate works at this frequency only.
3. **Wavelength**: The wavelength the design frequency gives in a medium of index 1, with the simulation's source frequency scale
4. **Port spacing**: Distance between the two inputs, and between the two outputs, in pixels. A value below what the design needs to keep the arms apart is raised to it, and the box shows the spacing used.
5. **Upper output**: Let the upper output's light leave the gate. Switched off, an absorber with a soft rise takes it in the last stretch of the arm.
6. **Lower output**: Let the lower output's light leave the gate. Switched off, an absorber with a soft rise takes it in the last stretch of the arm.
7. **Core width**: 
8. **Coupler gap**: 
9. **Coupler length**: 
10. **Total length**: 
11. **Input A**: 
12. **Input B**: 
13. **Upper output**: 
14. **Lower output**: 
15. **Core index**: Refractive index of the waveguide cores, 1.00 to 2.55 in steps of 0.01. It must be above the cladding's; the larger the difference, the narrower the cores and the tighter the bends.
16. **Cladding index**: Refractive index of the cladding around the cores, 1.00 to 2.55 in steps of 0.01.
17. **AR coating**: Thickness in pixels of the anti-reflection band at the ends ticked below, with the index √n of the core and of the cladding; 0 for none. A quarter-wave band, the least reflecting, is λ / (4 √n) pixels thick; the form shows it for the core.
18. **Quarter-wave coating**: The thickness of the least reflecting coating on the core, λ / (4 √n)

### Text label

![properties-text-label](Assets/properties-text-label.svg)

The form of a text label.

A text label: a line of text, or several, in a font, size and colour of your choice, shown over both pictures and, unless switched off, in exported videos and pictures. Use it to name what a scene shows, a source, a lens, a region of interest, or to put a title on an export. It is no optical element: the waves pass it as if it were not there, and changing it starts no new run. It is a part all the same: it is listed with the parts in the project tree, under its text instead of a name, and it is moved, turned, copied, grouped and undone as any part. On the pictures, a selected label shows a handle at its centre to move it, a lever to turn it, and a grip at the corner of its box that changes the size of its characters. A new label reads "Text" in Segoe UI, 50 pixels high, white.

**General**

- **Text**: The text shown on the pictures; Enter starts a new line.
- **Enabled**: Shows the label; a disabled label is drawn nowhere.
- **In the export**: Draws the label into exported videos and pictures as well as over the preview. Clear it for a note that is meant for you alone.
- **Group**: The group the label belongs to. See [Groups](#groups).

**Size and position**

- **X**, **Y**: The centre of the text in canvas pixels.
- **Angle**: Rotation about the centre in degrees, counter-clockwise on the screen; 0 is horizontal.

**Font**

- **Font type**: The font family, chosen from the fonts installed on the computer or typed in. Where the font is not installed, the program's own font is used, so a project opened on another computer shows its labels in that font until the font is installed there.
- **Character size**: The size of the characters in canvas pixels, 2 to 2000, so the text keeps its size relative to the scene in the preview and in an export of any size.
- **Font style**: Regular, bold, italic or bold italic.
- **Font colour**: The colour of the text.
- **Effect**: None, a drop shadow behind the text, or an outline around its characters, both in the effect colour; in the preview and in the export alike. Either keeps a label readable over a busy wave pattern.
- **Effect colour**: The colour of the drop shadow or the outline, white for a new label; greyed while there is no effect.

## Probes

A probe measures the wave where you put it and draws a graph over the picture of the layer it measures. A point probe records the field's amplitude, or the intensity's value or its integral, at one pixel over the steps of the run; a line probe records the values along a line from A to B at each frame. Add a probe with the second button of the project tree, which opens a menu: a standard probe, or under Probabilistic a counting or an imaging detector; it lands at the centre of the canvas, its line end to the right.

A probabilistic detector is a line probe that turns the intensity along its line into quantised detections, as a photon counter sees light: each step, every point of the line detects a random number of times, Poisson-distributed about the intensity there times the detector sensitivity (the detector's quantum efficiency and the scale from intensity to detections in one number). A counting detector adds the line's detections up and draws them step by step over time, the pulses of a photomultiplier: the denser, the brighter the line. An imaging detector keeps the detections of every point and draws them along the line, added up from the start of the run, so the intensity profile builds up from single detections as it does in a SPAD array or an image intensifier; scrubbed back, the picture shows fewer. Its histogram has bins of a settable width in pixels: the detections of a bin's pixels are added up, so wider bins fill faster and show less detail. The detections are drawn from the project's seed, so a project gives the same detections every time, and a new seed others. A probe's measurements are exported as CSV from its context menu, in the tree or on its graph box: a point probe one row per step, a line probe one row per frame, semicolons between the values and a header row; when the run is not complete, the export computes the values itself. Moving a probe or changing its graph needs no new run; a probe switched on, or a new one, is recorded by the next run, which starts by itself.

### The kinds of probes

![menu-add-probe](Assets/menu-add-probe.svg)

The Add probe menu of the project tree.

1. **Standard probe**: A standard probe: the field's amplitude, or the intensity's value or its integral, at a point over time or along a line.
2. **Probabilistic**: The detectors, in a submenu of their own.
3. **Correlation detector, g(2)**: A correlation detector: the intensities at the line's two ends, A and B, correlated over a delay τ, g(2)(τ) = ⟨I_A(t)·I_B(t+τ)⟩ / (⟨I_A⟩⟨I_B⟩), drawn as a histogram around τ = 0: 1 for uncorrelated or steady light, above 1 where the intensities fluctuate together.

![menu-add-probe-probabilistic](Assets/menu-add-probe-probabilistic.svg)

The Probabilistic submenu.

1. **Counting detector**: A counting detector: the detections of the whole line, step by step, as a photomultiplier's pulses, drawn over time. Their rate is the line's intensity times the sensitivity; each detection is a chance.
2. **Imaging detector**: An imaging detector: the detections at every point of the line added up over the run, as a SPAD array or an image intensifier builds an image, drawn along the line.

![menu-add-probe-standard](Assets/menu-add-probe-standard.svg)

The Standard probe submenu: the probes most often wanted, each set up for its measurement, so only its place remains to be chosen.

1. **Field amplitude – point**: The field at one pixel over time.
2. **Field amplitude – point, FFT**: The same with its graph set to Spectrum: the frequencies present at that pixel. See [Spectrum graphs](#spectrum-graphs).
3. **Field amplitude – line**: The field along a line at the frame shown.
4. **Intensity value – point**: The intensity at a pixel over time.
5. **Intensity value – line**: The intensity along a line at the frame shown.
6. **Integrated intensity – point**: The intensity added up from the start of the run: the energy that has reached the pixel.
7. **Integrated intensity – line**: The same along a line.

Below Probabilistic, **Correlation detector, g(2)** adds a detector that correlates the intensities at the two ends of its line. See [Correlation detector](#correlation-detector).

### Probe

![properties-probe](Assets/properties-probe.svg)

The form of a point probe of the field.

1. **Name**: Name shown in the project tree and in the graph title.
2. **Group**: The group the probe belongs to: it moves and turns with the group. (none) for no group.
3. **Start after step**: Step at which recording starts; 0 records from the first step.
4. **A x**: X of the probe pixel, or of the start of the line, in canvas pixels.
5. **A y**: Y of the probe pixel, or of the start of the line, in canvas pixels.
6. **B x**: X of the end of the line in canvas pixels; line probes only.
7. **B y**: Y of the end of the line in canvas pixels; line probes only.
8. **Detector**: A standard probe, or a probabilistic detector: counting, the detections of the whole line step by step over time; or imaging, the detections at every point of the line added up over the run. A detector is a line probe of the integrated intensity: choosing one sets the layer, the measurement and the kind.
9. **Detector sensitivity**: Expected detections per unit of intensity per step at a point of the line; detectors only. 0 detects nothing. A point source's wave is faint by the time it reaches a line a hundred pixels away, so the sensitivity is in the tens.
10. **Bin size**: Pixels of the line per bin of an imaging detector's histogram, 1 to 20; the detections of a bin's pixels are added up, and the graph shows the bin's total across them.
11. **Correlate**: What a correlation detector correlates: the two sites' intensities, smooth from the first steps; or photons, detections drawn from the intensities with the sensitivity, whose coincidences build the histogram up over the run as in a Hanbury Brown–Twiss experiment.
12. **Delay range**: A correlation detector's delays τ, from minus this to plus this many steps: the graph's width. A longer range costs more time every step.
13. **Delay bin**: Steps of delay per bar of a correlation detector's histogram, at most the delay range: each bar is the correlation averaged over its delays, one bar centred on τ = 0.
14. **Intensity window**: Steps over which a correlation detector averages the square of the field at each site into its intensity. One period of the source (16 steps at level 100) takes the wave's own oscillation out; a longer window smooths faster fluctuations away, as a slower detector would.
15. **Layer**: Field or Intensity: the output the probe samples and is drawn on.
16. **Measurement**: Recorded quantity. The field offers its amplitude only; the intensity layer its value, or the value integrated over the run.
17. **Kind**: A single point, or a line from A to B.

### Line probe

![properties-line-probe](Assets/properties-line-probe.svg)

The same form for a line probe of the intensity with a logarithmic value axis. A line probe's graph shows the values along the line from A to B at the frame shown, so the step axis settings do not apply; both ends have a handle on the picture, and the line between them shows where it measures.

1. **Name**: Name shown in the project tree and in the graph title.
2. **Group**: The group the probe belongs to: it moves and turns with the group. (none) for no group.
3. **Start after step**: Step at which recording starts; 0 records from the first step.
4. **A x**: X of the probe pixel, or of the start of the line, in canvas pixels.
5. **A y**: Y of the probe pixel, or of the start of the line, in canvas pixels.
6. **B x**: X of the end of the line in canvas pixels; line probes only.
7. **B y**: Y of the end of the line in canvas pixels; line probes only.
8. **Detector**: A standard probe, or a probabilistic detector: counting, the detections of the whole line step by step over time, as a photomultiplier's pulses; or imaging, the detections at every point of the line added up over the run, as a SPAD array builds an image. A probabilistic detector is a line probe of the integrated intensity. Or a correlation detector, g(2): the intensities at the line's two ends correlated over a delay, drawn around a delay of 0.
9. **Detector sensitivity**: Expected detections per unit of intensity per step at a point of the line: the detector's quantum efficiency and the scale from intensity to detections in one number. The detections are Poisson-distributed about intensity × sensitivity; 0 detects nothing.
10. **Bin size**: Pixels of the line per bin of an imaging detector's histogram, 1 to 20: the detections of a bin's pixels are added up, and the graph shows the bin's total across them. Wider bins fill faster and show less detail.
11. **Correlate**: What a correlation detector correlates: the two sites' intensities, smooth from the first steps; or photons, detections drawn from the intensities with the sensitivity, whose coincidences build the histogram up over the run as in a Hanbury Brown–Twiss experiment.
12. **Delay range**: A correlation detector's delays τ, from minus this to plus this many steps: the graph's width. A longer range costs more time every step.
13. **Delay bin**: Steps of delay per bar of a correlation detector's histogram, at most the delay range: each bar is the correlation averaged over its delays, one bar centred on τ = 0.
14. **Intensity window**: Steps over which a correlation detector averages the square of the field at each site into its intensity. One period of the source (16 steps at level 100) takes the wave's own oscillation out; a longer window smooths faster fluctuations away, as a slower detector would.
15. **Layer**: Output the probe samples and is drawn on.
16. **Measurement**: Recorded quantity. The field offers its amplitude only; the intensity layer its value, or the value integrated over the run.
17. **Kind**: A single point, or a line from A to B.

### Counting detector

![properties-counting-detector](Assets/properties-counting-detector.svg)

The same form for a counting detector. The detector sets the layer, the measurement and the kind, which are greyed; the graph shows the detections of the whole line step by step, so the step axis settings apply, and the bin size (6) does not.

1. **Name**: Name shown in the project tree and in the graph title.
2. **Group**: The group the probe belongs to: it moves and turns with the group. (none) for no group.
3. **Start after step**: Step at which recording starts; 0 records from the first step.
4. **A x**: X of the probe pixel, or of the start of the line, in canvas pixels.
5. **A y**: Y of the probe pixel, or of the start of the line, in canvas pixels.
6. **B x**: X of the end of the line in canvas pixels; line probes only.
7. **B y**: Y of the end of the line in canvas pixels; line probes only.
8. **Detector**: A standard probe, or a probabilistic detector: counting, the detections of the whole line step by step over time, as a photomultiplier's pulses; or imaging, the detections at every point of the line added up over the run, as a SPAD array builds an image. A probabilistic detector is a line probe of the integrated intensity. Or a correlation detector, g(2): the intensities at the line's two ends correlated over a delay, drawn around a delay of 0.
9. **Detector sensitivity**: Expected detections per unit of intensity per step at a point of the line: the detector's quantum efficiency and the scale from intensity to detections in one number. The detections are Poisson-distributed about intensity × sensitivity; 0 detects nothing.
10. **Bin size**: Pixels of the line per bin of an imaging detector's histogram, 1 to 20: the detections of a bin's pixels are added up, and the graph shows the bin's total across them. Wider bins fill faster and show less detail.
11. **Correlate**: What a correlation detector correlates: the two sites' intensities, smooth from the first steps; or photons, detections drawn from the intensities with the sensitivity, whose coincidences build the histogram up over the run as in a Hanbury Brown–Twiss experiment.
12. **Delay range**: A correlation detector's delays τ, from minus this to plus this many steps: the graph's width. A longer range costs more time every step.
13. **Delay bin**: Steps of delay per bar of a correlation detector's histogram, at most the delay range: each bar is the correlation averaged over its delays, one bar centred on τ = 0.
14. **Intensity window**: Steps over which a correlation detector averages the square of the field at each site into its intensity. One period of the source (16 steps at level 100) takes the wave's own oscillation out; a longer window smooths faster fluctuations away, as a slower detector would.
15. **Layer**: Output the probe samples and is drawn on.
16. **Measurement**: Recorded quantity. The field offers its amplitude only; the intensity layer its value, or the value integrated over the run.
17. **Kind**: A single point, or a line from A to B.

### Imaging detector

![properties-imaging-detector](Assets/properties-imaging-detector.svg)

The same form for an imaging detector. The detector sets the layer, the measurement and the kind, which are greyed; the graph shows the detections along the line from A to B, added up to the frame shown, in bins of the bin size (6), so the step axis settings do not apply.

1. **Name**: Name shown in the project tree and in the graph title.
2. **Group**: The group the probe belongs to: it moves and turns with the group. (none) for no group.
3. **Start after step**: Step at which recording starts; 0 records from the first step.
4. **A x**: X of the probe pixel, or of the start of the line, in canvas pixels.
5. **A y**: Y of the probe pixel, or of the start of the line, in canvas pixels.
6. **B x**: X of the end of the line in canvas pixels; line probes only.
7. **B y**: Y of the end of the line in canvas pixels; line probes only.
8. **Detector**: A standard probe, or a probabilistic detector: counting, the detections of the whole line step by step over time, as a photomultiplier's pulses; or imaging, the detections at every point of the line added up over the run, as a SPAD array builds an image. A probabilistic detector is a line probe of the integrated intensity. Or a correlation detector, g(2): the intensities at the line's two ends correlated over a delay, drawn around a delay of 0.
9. **Detector sensitivity**: Expected detections per unit of intensity per step at a point of the line: the detector's quantum efficiency and the scale from intensity to detections in one number. The detections are Poisson-distributed about intensity × sensitivity; 0 detects nothing.
10. **Bin size**: Pixels of the line per bin of an imaging detector's histogram, 1 to 20: the detections of a bin's pixels are added up, and the graph shows the bin's total across them. Wider bins fill faster and show less detail.
11. **Correlate**: What a correlation detector correlates: the two sites' intensities, smooth from the first steps; or photons, detections drawn from the intensities with the sensitivity, whose coincidences build the histogram up over the run as in a Hanbury Brown–Twiss experiment.
12. **Delay range**: A correlation detector's delays τ, from minus this to plus this many steps: the graph's width. A longer range costs more time every step.
13. **Delay bin**: Steps of delay per bar of a correlation detector's histogram, at most the delay range: each bar is the correlation averaged over its delays, one bar centred on τ = 0.
14. **Intensity window**: Steps over which a correlation detector averages the square of the field at each site into its intensity. One period of the source (16 steps at level 100) takes the wave's own oscillation out; a longer window smooths faster fluctuations away, as a slower detector would.
15. **Layer**: Output the probe samples and is drawn on.
16. **Measurement**: Recorded quantity. The field offers its amplitude only; the intensity layer its value, or the value integrated over the run.
17. **Kind**: A single point, or a line from A to B.

### Spectrum graphs

![properties-probe-graph](Assets/properties-probe-graph.svg)

The Graph and Axes sections of a probe's form, here a point probe's.

A point probe and a counting detector can show their recording as a spectrum instead of over time: the amplitude of each frequency, against the source frequency. A source at frequency 50 shows its peak at 50; a pulse shows a broad hump, the broader the shorter the pulse; a non-linear material shows its harmonics as further peaks. The recording and the CSV export stay the values over time. The settings are in the probe's form:

- **Graph**: Waveform, the values against the step, or Spectrum.
- **Time constant**: Steps over which the spectrum is taken: each sample counts with a weight that falls by a factor e every time constant of age. A short one follows changes quickly with broad peaks; a long one gives sharp peaks that react slowly.
- **Maximum frequency**: The upper end of the frequency axis, on the scale of a source's frequency. Raise it above 255 to see higher harmonics; the axis stops at the highest frequency the grid can carry.
- **Average the spectrum**: Averages the spectrum over the whole recording since the start step instead of following the last time constants, so a random signal such as fluorescence gives a smooth curve that settles as the run goes on, while a steady line keeps its height.
- **Smoothing**: Smooths the curve over this width, in the units of the horizontal axis: pixels along a line, frequency units of a spectrum; 0 for none. Wider gives a calmer curve with broader, lower peaks. It applies to a spectrum and to the profile of a line probe, and is greyed for a graph over time; the recording and the CSV export are never smoothed.
- **X-axis title**, **Y-axis title**: Name the axes beside their numbers; untick them to give the plot the room.

### Correlation detector

![properties-correlation-detector](Assets/properties-correlation-detector.svg)

The form of a correlation detector.

A correlation detector, g(2), compares the intensities at the two ends of its line, A and B, over a delay τ: g(2)(τ) is the average of the intensity at A times the intensity at B τ steps later, divided by the product of their averages. Its graph is a histogram around τ = 0. Steady light, such as a coherent laser beam, gives 1 at every delay: what happens at A says nothing about B. Light that fluctuates, such as the light of an incoherent source, gives more than 1 around τ = 0, since the two sites are bright and dark together; the peak is as wide as the light's coherence time, and it fades as A and B move apart beyond the area of coherence. This is the measurement of Hanbury Brown and Twiss; the examples 6.4 and 6.5 show both cases. Its settings are in the probe's form:

- **Delay range**: The delays, from minus this to plus this many steps: the graph's width. A longer range costs more time every step.
- **Delay bin**: Steps of delay per bar of the histogram; each bar is the correlation averaged over its delays, one bar centred on τ = 0.
- **Intensity window**: Steps over which the detector averages the square of the field at each end into its intensity. One period of the source, 16 steps at frequency 100, takes the wave's own oscillation out; a longer window smooths faster fluctuations away, as a slower detector would.
- **Correlate**: Intensities, which gives a smooth histogram from the first steps; or Photons, single detections drawn from the intensities with the detector sensitivity, whose coincidences build the histogram up over the run, as in the real experiment.

## Groups

A group is a simple way to keep things together: a few sources, parts and probes that move and turn as one, as a group of shapes does in a drawing program. A laser cavity of a gain medium and two reflectors, a lens with its probe, or a source with the slit it lights can be placed and aimed as one unit, and stays in shape while you do.

Groups are deliberately simple:

- An item belongs to one group at the most. Putting it into another group takes it out of the first.
- A group holds sources, parts and probes, never another group: there are no groups within groups. To move two groups together, select both.
- A group is a set of items, nothing more. It changes nothing in a run, and its members keep every setting of their own; a member switched off stays in the group.

**Making a group.** Select the items, on the pictures or in the tree, and choose Group > New group from the context menu of a picture or a row: a new group, Group 1, Group 2 and so on, holds them, its centre at the middle of their positions. Group > a group's name puts the selection into that group, Group > No group takes it out. Each source's, part's and probe's form has a Group box that does the same for one item. The Groups folder of the project tree lists the groups; its plus adds an empty group.

**Moving and turning.** Click any member's handle and the group's own handle appears at the group's centre, with a lever to turn it, as a part has. Dragging the group's handle, or a member's handle, or nudging either with the arrow keys, moves the whole group; dragging the lever turns every member about the centre, its position and its own angle, a beam's direction and a composite source's grid with it (Shift turns in steps of 15 degrees). When the members cover the centre, the handle is drawn beside them, with a dotted line to the point it turns about. A group's row in the tree opens its form:

![properties-group](Assets/properties-group.svg)

The form of a group.


- **Name**: The group's name, unique in the project; its members name it in their Group box.
- **Enabled**: Switches every member on or off at once; a dash shows that the members differ. Space on the group's row does the same.
- **Centre x**, **Centre y**: The group's centre in canvas pixels, the point it turns about. A change moves every member along.
- **Rotation**: How far the group has been turned, in degrees, counter-clockwise on the screen. A change turns every member about the centre.
- **Re-centre**: Puts the centre back at the middle of the members' positions, for instance after a member has been moved on its own.

**Changing one member within its group.** Since a member's handle moves the whole group, a member is moved on its own by editing it within its group: double-click its handle on a picture or its row in the tree, press Enter on its handle, or choose Group > Edit within group from its context menu. Its handles, outline, lever and name turn cyan to show that it is being edited by itself; now dragging, nudging and turning it leaves the rest of the group where it is, and its form can be changed as always. The same action again, or selecting anything else, ends it: the member is fixed to its group once more, and the group's centre moves to the middle of its members' new positions.

**Copying and removing.** Duplicate (Ctrl+D) on a group copies it with all its members, the copy placed beside the original, and the copies form a new group of their own; copying a single member puts the copy in the member's group. Removing a group leaves its members where they are, in no group; removing a member takes it out of its group.

## Colour schemes

The pictures are coloured through a colour scheme: a gradient of colour stops mapped onto the values of a picture. The Display settings pick a scheme for each picture from the schemes that ship with the program, your own schemes, saved as .wdscheme files in the `ColorSchemes` folder of your WaveDude Next data (`%LOCALAPPDATA%\WaveDudeNext\ColorSchemes`), and the schemes of the project, which are saved in its file and listed in the Colour schemes group of the tree. The picker in the Display form also offers Load from file… and Edit a copy in the project…, which makes a project scheme from the chosen one so you can change it. Renaming a project scheme keeps the pictures that use it.

![properties-colour-scheme](Assets/properties-colour-scheme.svg)

The form of a project's colour scheme.

1. **Name**: Name the display settings refer to.
2. **Kind**: Field or Intensity, the output the scheme is meant for; the pickers list it for that output only.
3. **Description**: Free text: what the scheme is, where it comes from.
4. **Based on**: Copies the stops of an existing scheme into this one, to change them from there.
5. **The gradient**: The scheme's colours from the lowest value to the highest, with a marker under every stop in the stop's colour. Drag a marker to move its stop along the gradient; a stop dragged past another changes places with it, and the rows below follow. Click on the gradient to add a stop at that place, in the colour the gradient has there. To remove a stop, drag its marker away from the gradient, up or down, until it fades, and release it there, or double-click the marker; the last stop stays. With the keyboard, the gradient is one stop of the Tab key: Left and Right move the selected stop by a hundredth, by a tenth with Shift; Page Up and Page Down select the stop before or after it; Del removes it.
6. **A stop**: Its position along the gradient, 0 at the lowest value to 1 at the highest; its colour swatch, which opens the picker (Space opens it, Enter keeps the colour, Escape puts the old one back); the colour as #RRGGBB, applied with Enter; and a button that removes the stop.
7. **Add a stop**: Inserts a stop in the widest gap, with the gradient's colour there.

In the picker, the square sets the saturation (Left, Right) and the brightness (Up, Down) and the bar the hue (Up and Down by a degree); Shift moves by ten steps; the channel boxes take 0 to 255.
