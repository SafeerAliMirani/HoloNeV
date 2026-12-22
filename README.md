<p align="center">
  <img src="docs/banner.png" alt="HoloNeV: full-scale mouse hippocampal CA1 in mixed reality" width="100%">
</p>

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-MIT-blue.svg" alt="Licence: MIT"></a>
  <img src="https://img.shields.io/badge/Unity-2022.3%20LTS-222222.svg?logo=unity&logoColor=white" alt="Unity 2022.3 LTS">
  <img src="https://img.shields.io/badge/URP-14.0-5a5a5a.svg" alt="URP 14">
  <img src="https://img.shields.io/badge/OpenXR-1.10-8a2be2.svg" alt="OpenXR 1.10">
  <img src="https://img.shields.io/badge/MRTK-2.8.3-0078d4.svg" alt="MRTK 2.8.3">
  <img src="https://img.shields.io/badge/device-HoloLens%202-0078d4.svg" alt="HoloLens 2">
  <img src="https://img.shields.io/badge/language-C%23-239120.svg" alt="C#">
  <img src="https://img.shields.io/badge/paper-under%20review-orange.svg" alt="Paper: under review">
</p>

<p align="center">
  <a href="#how-it-works">How it works</a> ·
  <a href="#repository-layout">Layout</a> ·
  <a href="#requirements">Requirements</a> ·
  <a href="#getting-started">Getting started</a> ·
  <a href="#benchmark">Benchmark</a> ·
  <a href="#data">Data</a> ·
  <a href="#citation">Citation</a> ·
  <a href="#licence">Licence</a>
</p>

HoloNeV shows a full-scale model of the mouse hippocampal CA1 region as a hologram on Microsoft HoloLens 2. It reads the 288,027 soma positions of the model from a CSV file, draws them on a workstation GPU with indirect instancing (one `DrawMeshInstancedIndirect` call per eye), and streams the rendered frames to the headset through Holographic Remoting. The hologram stays anchored in the room, so the user can walk around it.

<table align="center">
  <tr>
    <td align="center"><b>288,027</b><br><sub>neurons in one hologram</sub></td>
    <td align="center"><b>1.52 ms</b><br><sub>GPU time per frame, single view</sub></td>
    <td align="center"><b>3.67 ms</b><br><sub>GPU time per frame, stereo</sub></td>
    <td align="center"><b>60 FPS</b><br><sub>with the headset connected</sub></td>
    <td align="center"><b>3.46 MB</b><br><sub>position data on the GPU</sub></td>
  </tr>
</table>

<p align="center">
  <img src="docs/demo.gif" alt="The CA1 point cloud seen as a hologram in a room, recorded through the HoloLens 2" width="480">
</p>
<p align="center">
  <sub>The CA1 model recorded through the HoloLens 2 (first 12 s of the supplementary video).</sub>
</p>

This repository contains the Unity project, the position file and the benchmark logs used in:

> S. A. Mirani, P. Memon, P. Enrico, L. L. Bologna, M. Ali, M. Migliore, S. M. G. Solinas.
> HoloNeV: Interactive Mixed-Reality Visualisation of a Full-Scale Mouse Hippocampal CA1 Point Cloud.
> Submitted to *Electronics* (MDPI), 2026.

## How it works

```mermaid
flowchart LR
    subgraph WS["Workstation"]
        direction LR
        A["network.csv<br/>ID, X, Y, Z in µm"] --> B["NeuronDataLoader<br/>centre and scale"]
        B --> C["NeuronRenderer<br/>GPU position buffer"]
        C --> D["Indirect instancing<br/>one draw call per eye"]
        K["Keyboard<br/>R, H, J"] --> C
    end
    E["Holographic Remoting<br/>5 GHz WiFi"]
    subgraph HL["Headset"]
        F["HoloLens 2<br/>see-through display"]
    end
    D -- "rendered frames" --> E
    E --> F
    F -. "head pose" .-> D
```

All rendering runs on the workstation. The headset decodes and displays the frames and sends the head pose back.

## Repository layout

```text
unity_project/
  Assets/Scripts/      NeuronDataLoader.cs      CSV loading, centring and scaling
                       NeuronRenderer.cs        GPU buffer and indirect draw
                       NeuronController.cs      placement and keyboard controls
                       PerformanceBenchmark.cs  benchmark sweep and logging
  Assets/Resources/    NeuronVisualizationShaderURP.shader and material
  Assets/Scenes/       HoloNeV.unity (parameter values used in the paper)
  Assets/Dataset/      network.csv (288,027 soma positions)
  Packages/            package manifest and Mixed Reality packages
benchmark_logs/        per-frame and summary CSV files of the benchmark runs
docs/                  figures shown on this page
```

## Requirements

| Component | Version |
|:---|:---|
| Unity | 2022.3.20f1 (LTS) |
| Render pipeline | URP 14.0.10, Direct3D 11 |
| XR | OpenXR Plugin 1.10.0, Mixed Reality OpenXR Plugin 1.11.2, MRTK 2.8.3 |
| Also in the manifest | MRTK3 core 3.0.0, standard assets 3.2.0 and tools 3.0.4, MRTK Graphics Tools 0.5.12 |
| Other | CsvHelper 30.0.1 (included in `Assets/Plugins`) |
| Headset | Microsoft HoloLens 2 with the Holographic Remoting Player |

The project was developed and measured on Windows 11 with an Intel Xeon W-2265, 72 GB RAM and an NVIDIA RTX A5500. The Mixed Reality packages are included as `.tgz` files in `unity_project/Packages/MixedReality`, so the project resolves without the Mixed Reality Feature Tool.

## Getting started

### In the Unity Editor

1. Clone the repository and open `unity_project` with Unity 2022.3.20f1.
2. Open `Assets/Scenes/HoloNeV.unity`.
3. Press Play. The point cloud is placed about 1.5 m in front of the camera.

### On the HoloLens 2

1. Start the Holographic Remoting Player on the headset and note the IP address it shows.
2. In Unity, open **Mixed Reality > Remoting > Holographic Remoting for Play Mode**, enter the IP address of the headset and enable remoting.
3. Press Play. The workstation and the headset must be on the same network; a 5 GHz WiFi link is recommended.

### Controls

| Key | Action |
|:---:|:---|
| <kbd>R</kbd> | Start or stop rotation (30 degrees per second) |
| <kbd>H</kbd> | Hold to scale up (0.05 per frame, maximum 5.0) |
| <kbd>J</kbd> | Hold to scale down (0.05 per frame, minimum 0.1) |
| <kbd>B</kbd> | Start the benchmark sweep (see [Benchmark](#benchmark)) |

Head movement changes the viewpoint. Hand tracking is not used in this version.

### Parameters

The values used in the paper are stored in the scene and take precedence over the defaults in the scripts.

| Parameter | Value |
|:---|:---|
| Position scale | 1e-4 (micrometres to Unity units) |
| Point size | 0.001 |
| Instance mesh | cube (24 vertices); a sphere (515 vertices) is used for comparison |
| Subset sampling | uniform random |

## Benchmark

### Running the sweep

`PerformanceBenchmark.cs` is attached to the scene. Press <kbd>B</kbd> in Play mode to start the sweep, which takes about four minutes. For unattended runs, tick *Auto Start* on the component, as was done for the measurements in the paper.

The sweep covers:

- six neuron counts: 100, 1,000, 10,000, 50,000, 100,000 and 288,027;
- two instance meshes: cube and sphere;
- three states: static, rotation and scaling.

Each condition has a 1.5 s settle time, a 1 s warm-up and a 5 s measurement window. Frame time is taken from `Time.unscaledDeltaTime`; CPU main-thread and GPU times come from the Unity `FrameTimingManager`, and GPU memory from the Profiler. Frame Timing Stats must stay enabled in the Player settings.

### Output files

Two CSV files are written per run to `Application.persistentDataPath/Benchmark` (on Windows, `%USERPROFILE%\AppData\LocalLow\UNISS\HoloNeV\Benchmark`):

- a per-frame file (mesh, xr_active, neurons, state, frame, ms, fps, cpu_main_ms, gpu_ms);
- a summary file with one row per condition (mean, median, standard deviation, 95th and 99th percentiles, 1% low, CPU, GPU and GPU memory).

### Results reported in the paper

The logs of the runs reported in the paper are in [`benchmark_logs`](benchmark_logs); [`benchmark_logs/README.txt`](benchmark_logs/README.txt) lists which file belongs to which table. For the full dataset with the cube mesh:

| Configuration | GPU time per frame | Frame rate |
|:---|---:|:---|
| Workstation, single view | 1.52 ms | 446 FPS |
| HoloLens 2 connected, stereo | 3.67 ms | 60 FPS (paced by the headset display) |

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/performance-dark.png">
    <img src="docs/performance.png" alt="Line plot of GPU and CPU main-thread time per frame against neuron count, from 100 to 288,027 neurons, with the 16.7 ms budget of a 60 Hz display marked" width="520">
  </picture>
</p>
<p align="center">
  <sub>GPU and CPU main-thread time per frame on the workstation (cube mesh, static scene, single view).</sub>
</p>

All measurements were taken in Unity Editor play mode on the workstation. Nothing was logged on the headset.

## Data

`unity_project/Assets/Dataset/network.csv` has one row per neuron with the columns ID, X, Y, Z (micrometres, no header). The positions were generated from the mouse CA1 scaffold model of Gandolfi et al.:

> D. Gandolfi, J. Mapelli, S. Solinas, R. De Schepper, A. Geminiani, C. Casellato, E. D'Angelo, M. Migliore.
> A realistic morpho-anatomical connection strategy for modelling full-scale point-neuron microcircuits.
> *Scientific Reports* 12, 13864 (2022). https://doi.org/10.1038/s41598-022-18024-y

Any CSV file with the same four columns can be loaded by changing the file path on the `NeuronDataLoader` component (relative to `Assets/`). Only the CA1 file has been tested.

## Citation

If you use this code or the benchmark data, please cite the paper above. The article is under review; until it is published, the following entry can be used. It will be updated when the article is published.

```bibtex
@unpublished{mirani2026holonev,
  author = {Mirani, Safeer Ali and Memon, Pirah and Enrico, Paolo and
            Bologna, Luca Leonardo and Ali, Maqsood and Migliore, Michele and
            Solinas, Sergio M. G.},
  title  = {{HoloNeV}: Interactive Mixed-Reality Visualisation of a Full-Scale
            Mouse Hippocampal {CA1} Point Cloud},
  note   = {Submitted to Electronics (MDPI)},
  year   = {2026}
}
```

If you use the positions in `network.csv`, please also cite Gandolfi et al. (2022), listed under [Data](#data).

## Licence

The code written for HoloNeV is released under the MIT licence (see [`LICENSE`](LICENSE)). Third-party packages are redistributed under their own licences, listed in [`NOTICE`](NOTICE).

## Funding

This work was funded by the project IR00011 EBRAINS-Italy, European Union NextGenerationEU (CUP B51E22000150006), and by the Italian MUR through the FeNeL project, PNRR M4.C2.1.1, PRIN 2022 No. 2022JE5SK2 (CUP J53D23000730006).

## Contact

Sergio M. G. Solinas, University of Sassari: [smgsolinas@uniss.it](mailto:smgsolinas@uniss.it)
