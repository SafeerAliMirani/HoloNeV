# HoloNeV

Unity project and benchmark data for the paper:

> S. A. Mirani, P. Memon, P. Enrico, L. L. Bologna, M. Ali, M. Migliore, S. M. G. Solinas.
> *HoloNeV: Interactive Mixed-Reality Visualisation of a Full-Scale Mouse Hippocampal CA1 Point Cloud.* Electronics (MDPI), under review.

HoloNeV loads the 288,027 soma positions of a full-scale mouse CA1 scaffold model from a CSV file, draws them with GPU indirect instancing (one `DrawMeshInstancedIndirect` call per eye) on a workstation, and streams the frames to a Microsoft HoloLens 2 through Holographic Remoting.

## Contents

| Folder | What it is |
|---|---|
| `unity_project/` | The Unity project used for all measurements in the paper |
| `unity_project/Assets/Scripts/` | `NeuronDataLoader.cs` (CSV loading, centring, scaling), `NeuronRenderer.cs` (GPU buffer and indirect draw), `NeuronController.cs` (placement and R/H/J keyboard controls), `PerformanceBenchmark.cs` (benchmark sweep) |
| `unity_project/Assets/Resources/` | `NeuronVisualizationShaderURP.shader` and its material |
| `unity_project/Assets/Scenes/HoloNeV.unity` | The scene, with the parameter values used in the paper |
| `unity_project/Assets/Dataset/network.csv` | 288,027 soma positions (ID, X, Y, Z in µm, no header) |
| `benchmark_logs/` | Raw per-frame and summary CSVs of the three benchmark runs and a README describing them |

## Requirements

- Unity **2022.3.20f1** (open the project with exactly this version to avoid an upgrade)
- Windows with a Direct3D 11 GPU (tested on an NVIDIA RTX A5500)
- For the headset: Microsoft HoloLens 2 with the Holographic Remoting Player, on the same network
- Packages (resolved from `Packages/manifest.json`; the Mixed Reality packages are included as `.tgz` files in `Packages/MixedReality/`): URP 14.0.10, OpenXR 1.10.0, Microsoft Mixed Reality OpenXR 1.11.2, MRTK 2.8.3. CsvHelper 30.0.1 is in `Assets/Plugins/`.

## Running

1. Open `unity_project/` in Unity 2022.3.20f1 and open `Assets/Scenes/HoloNeV.unity`.
2. Press Play. The benchmark component in the scene starts automatically (it sweeps the neuron counts, meshes and interaction states and writes the logs); disable it for interactive use. Keys: **R** toggles rotation (30°/s), **H** / **J** scale up / down.
3. To view on the HoloLens 2: start the Holographic Remoting Player on the headset; in Edit → Project Settings → XR Plug-in Management → OpenXR (Windows standalone tab), enable **Holographic Remoting for Play Mode** (disabled by default) and enter the headset's IP address; then press Play.
4. Frame-timing statistics (Player settings → Frame Timing Stats) are enabled so that the benchmark can read GPU times.

The parameter values used in the paper (scale factor 1e-4, point size 0.001, random sampling for subsets, settle/warm-up/measure 1.5/1/5 s, the neuron counts) are stored in the scene and override the script defaults.

## Benchmark

`PerformanceBenchmark.cs` sweeps neuron counts (100 to 288,027), two instance meshes (cube, sphere) and three interaction states (static, rotation, scaling), and writes per-frame and summary CSVs to `Application.persistentDataPath/Benchmark`. See `benchmark_logs/README.txt` for which file corresponds to which table in the paper.

## Data

`network.csv` was generated from the mouse CA1 scaffold model of Gandolfi et al. (2022), whose code is available on the EBRAINS Knowledge Graph (Scaffold model of mouse CA1 hippocampus, v1.0-modeldb).

## Licence

The authors' own code and documentation are released under the MIT licence (see `LICENSE`). Third-party packages keep their own licences; see `THIRD_PARTY_NOTICES.md`.
