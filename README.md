# HoloZens
App for creating 3D [Specular Holograms](https://en.wikipedia.org/wiki/Specular_holography) 
on 2D surfaces.  Also known as abrasion holograms or [Chatoyant](https://en.wikipedia.org/wiki/Chatoyancy) 
holograms.  

<center> 

[![Aza HoloZens youtube video](https://i.ytimg.com/vi/1uku3OEgDNg/hqdefault.jpg?sqp=-oaymwEcCNACELwBSFXyq4qpAw4IARUAAIhCGAFwAcABBg==&rs=AOn4CLDmtLtot2FTjpBS1rR6wLmUO8Q8xg)](https://www.youtube.com/watch?v=1uku3OEgDNg)

Quick overview @ https://www.youtube.com/watch?v=1uku3OEgDNg.

</center> 


This started as a fork of Mike Miller's https://github.com/mymikemiller/scratchhologram (see [changelist history](https://github.com/aaronse/hz-scratch-hologram/commits/master/)
for functional/perf edits I've made since).

Use this app to convert **Basic** 3D models (with very few faces/triangles) from .STL to 
.SVG image files that can be used in your CNC/Laser CAM software (e.g. EstlCam, Fusion 360, LightBurn, etc...) 
to generate .GCODE toolpaths executable by your machine.

Am using this app to lightly scratch and etch glossy acrylic, or metal surfaces using diamond drag bit held by a custom 
mount that's flexible in vertical Z axis, but rigid in XY...

https://www.printables.com/model/419594-v1e-lowrider-3-pen-drag-knife-drag-bit-rdz-engrave
[![Aza drag bit mount](https://media.printables.com/media/prints/419594/images/5418202_a390826c-3e65-4365-9d4a-ce38ffb65e9c_1b002f5e-2543-437f-aff7-a492db779c65/thumbs/inside/1280x960/png/holozens-thumbnail-5.webp)](https://www.printables.com/model/419594-v1e-lowrider-3-pen-drag-knife-drag-bit-rdz-engrave)

## History, Related work and Acknowledgments
Myself and other V1E forum members stumbled (~2023/2) onto [Steve Mould's Specular Hologram video](https://www.youtube.com/watch?v=sv-38lwV6vc),
we collectively had a [speculative discussion](https://forum.v1e.com/t/drag-knife-and-laser-etched-specular-holograms/36888) 
on how to get our CNC/Laser machines to achieve great results.  Steve painstakingly made the holograms with a compass, showing what's possible by hand.  
We wanted to see what's possible with our CNCs and Lasers.

Some info and resources I stumbled across when researching into background, options and alternatives...

* Steve Mould’s [discord channel ](https://discord.com/channels/953683272754413668/1049781679377621014/1077586765386362950) has misc posts on Specular Holograms.
* Mike Miller's [scratchhologram C# code ](https://github.com/mymikemiller/scratchhologram) that 
* 1981 Article on Holographic Engraving [http://www.garfield.library.upenn.edu/essays/v5p348y1981-82.pdf ](http://www.garfield.library.upenn.edu/essays/v5p348y1981-82.pdf)
* 1995 Drawing Holograms by Hand (using compass), W. Beaty [SCIENCE HOBBYIST: Drawing holograms by hand ](http://amasci.com/amateur/hand1.html) and [Holography without Lasers: Hand-drawn Holograms [SCIENCE HOBBYIST] ](http://www.amasci.com/amateur/holo1.html)
* 2009-1-13 Abrasion Hologram Printer, Mike Miller, Daniel Wrachford, Spencer Kennedy, [Abrasion Hologram Printer - YouTube ](https://www.youtube.com/watch?v=JaGZ651U4j4)
* 2010-11-30 Specular Holography, Matthew Brand [https://arxiv.org/pdf/1101.0301.pdf ](https://arxiv.org/pdf/1101.0301.pdf)
* 2012/7/22 [Drawing lightfields: handdrawn approaches to abrasion holography, Tristan Duke, MIT Talk ](https://www.youtube.com/watch?v=NSxJ4uFWb5g)
* 2011 - 2014 Object and Scene datasets at [https://rgbd-dataset.cs.washington.edu/ ](https://rgbd-dataset.cs.washington.edu/)
* 2017-2018 Mike Miller shared scratch-hologram app, [C# Code on GitHub ](https://github.com/mymikemiller/scratchhologram)
    * Can load .x3d files, simulate and generate arcs on the view plane…  (HoloZens was forked from this).
    ![](https://us2.dh-cdn.net/uploads/db5587/original/3X/c/c/cce23ab90d071aa180e4fe093ecd3c97cba644f9.jpeg)
    * Example of the app running @ https://www.youtube.com/watch?v=JaGZ651U4j4
* 2020 CODE @ [GitHub - shchuko/ScratchedHologramFrom3D: Scratched hologram creation tool ](https://github.com/shchuko/ScratchedHologramFrom3D)
* 2020 CNC + Servo for Arcs [https://www.instructables.com/The-Scribe-bot-a-Machine-to-Create-Scratch-Hologra/ ](https://www.instructables.com/The-Scribe-bot-a-Machine-to-Create-Scratch-Hologra/)
* YouTube Playlist Hologram scratch abrasion videos @ [Holograms scratch abrasion - YouTube ](https://www.youtube.com/playlist?list=PL60100E8F3572CEB1)
  * Checkout hologram on Star Wars vinyl records.
* Very different from Red Laser Holograms [LitiHolo 3D Hologram Printer Video Intro - YouTube ](https://www.youtube.com/watch?v=tbLrAwaqdN8)
* $50 Holocraft app, is listed for sale @ https://deftware.myshopify.com/products/holocraft, looks 
  interesting.  I have **NOT** tried the app.  Mentioning here incase it's a good fit for what     
  you're looking for.


## Using HoloZens
On Windows 10 or Windows 11, download `HoloZens-<version>-Setup.exe` from
[GitHub Releases](https://github.com/aaronse/hz-scratch-hologram/releases), when available.
Choose the installer asset, not GitHub's "Source code" archives.
Run Setup and launch **HoloZens** from the Start menu. No Visual Studio or build tools are needed.

The installer is unsigned, so Windows or your browser may display security warnings; some managed
computers or Windows security policies may block it. Packaging does not bypass those policies.

HoloZens requires [.NET Framework 4.8 or later](https://dotnet.microsoft.com/download/dotnet-framework/net48),
which is already included with recent Windows 10 versions and Windows 11. Setup checks this prerequisite
and explains how to install it if missing; it does not download or install the runtime automatically.
The app installs for the current user without administrator rights. Installing a missing runtime may
require administrator rights.

The bundled `v1e-10mm.stl` model opens at startup, and other STL/X3D samples appear in the model
dropdown. Use **Open** to load your own models and
**Export SVG** to save an SVG plus its companion JSON file to a folder you can write to.
X3D imports support `IndexedFaceSet` meshes and `Box` primitives (without `USE` references);
other geometry types and scene transforms are not supported.
Logs are written to `%LOCALAPPDATA%\HoloZens\HoloZens.log`, not the installation directory.
Install a newer release over the existing installation to update; uninstall through Windows Settings.
Uninstalling leaves your application-data logs and exported files intact.

Watch the YouTube video for quick overview, ping me if you want more detailed video/instructions showing 
how to use.  I'll try to put something together if there's enough interest.

Please share if you make something interesting and/or learn techniques that are helpful to know.  Cheers!

## Building and debugging in VS Code

On Windows, install VS Code with the Microsoft C# extension and Visual Studio 2022 or Build Tools
with the .NET desktop build tools and .NET Framework 4.8 targeting pack. Open the repository folder
in VS Code. Press **Ctrl+Shift+B** to restore packages and build Debug, **F5** to build and debug,
or **Ctrl+F5** to build and start without debugging. The Debug executable and bundled sample models
are placed in `ScratchTest\bin\Debug`.

If VS Code reports that debug type `clr` is not supported, ensure the Microsoft **C#**
(`ms-dotnettools.csharp`) extension is installed and enabled for this workspace, then reload the
window. The .NET Framework debugger requires a 64-bit process and portable Debug symbols.

## Building and packaging

Install Visual Studio 2022 (or Build Tools) with the .NET desktop build tools and .NET Framework 4.8
targeting pack, plus [Inno Setup 6 or 7](https://jrsoftware.org/inno-setup).
From a PowerShell prompt in the repository root:

```powershell
.\installer\Build-Installer.ps1
```

For a compiler outside its standard installation directory:

```powershell
.\installer\Build-Installer.ps1 -InnoSetupCompiler 'C:\Tools\Inno Setup\ISCC.exe'
```

The script restores NuGet packages, builds Release, runs the regression checks, and creates an
**unsigned** installer in `dist`. No signing keys, certificates, or signing services are used.
The installer version is taken from `AssemblyFileVersion` in
[`ScratchTest/Properties/AssemblyInfo.cs`](ScratchTest/Properties/AssemblyInfo.cs);
increment it before publishing a newer release. Keep the installer's `AppId` unchanged so updates
reuse the existing installation.

To run regression checks independently after building:

```powershell
powershell.exe -NoProfile -STA -File .\tests\Run-RegressionTests.ps1
```

These checks verify box geometry, import and refresh the bundled models at multiple view angles and with reversed
front/back settings, check face normals for repeated vertices and zero-area geometry, exercise
SVG/JSON exports and culture invariance, and verify
startup model rendering, timer-paced glow repainting, sample discovery, dialog defaults, and per-user
logging from an unrelated working directory.
Before publishing, also test the installer on a clean Windows machine without Visual Studio,
including application launch, model import/export, upgrading, and uninstalling.

Face normals use the entire polygon, including faces that repeat coordinates under different vertex
indices. Zero-area faces retain their edges but do not occlude other geometry; a warning is logged
when such a face is loaded.

## More Info
Consider checking out [https://forum.v1e.com/t/drag-knife-and-laser-etched-specular-holograms/36888](https://forum.v1e.com/t/drag-knife-and-laser-etched-specular-holograms/36888),
shared more info/context there, myself and others interested in this topic might be able to respond 
to questions there.


## Export GCODE 
NOPE.  Not happening, at least for now...  Initially, was planning to add Export GCODE feature, even wrote the code...  
But I don't want bugs/misuse to cause harm to User's machine, stock or $$$ bits, especially given cost 
of diamond drag bits and nice materials.

That said, here's some related info and inspiration for the bold...

[G2-G3 Arc/Circle Move, Marlin docs](https://marlinfw.org/docs/gcode/G002-G003.html)

// TODO:... int plungeRate = 3; plungeRate, Angle, Elipsis for distortion correction...
//int rapidXY = 4000;
//int zLift = 4;
//float toolDepth = 0.25f;

```c#
StringBuilder sbGcode = gcode.sbGcode;
sbGcode.AppendLine($"G0 X{x1} Y{y1} F{rapidXY}");   // Rapid to arc start
sbGcode.AppendLine($"G0 Z{toolDepth}");             // Z Plunge
sbGcode.AppendLine($"G2 X{x2} Y{y2} R{r}");         // Arc Move, Clockwise
sbGcode.AppendLine($"G0 Z{zLift}");                 // Z Lift
```


