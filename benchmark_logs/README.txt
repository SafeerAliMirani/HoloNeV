HoloNeV benchmark runs (captured by S. Solinas, RTX A5500 workstation, 2026-09-17)

All runs were made with the application in Unity Editor play mode on the
workstation. All values were logged on the workstation; nothing was logged on
the HoloLens 2 itself.

summary_/frametimes_workstation_20260917_152513.csv
    Workstation only, no HoloLens, single view, VSync disabled.
    -> Source for Table 3, Figure 7, Table 4 and Table A1 of the paper.

summary_/frametimes_workstation_20260917_154207.csv   (headset connected, run 1)
summary_/frametimes_workstation_20260917_154804.csv   (headset connected, run 2)
    HoloLens 2 connected via Holographic Remoting, Multi-Pass stereo (both eyes
    rendered on the workstation). The application frame rate is paced by the
    headset display at about 60 Hz. The files are auto-named "workstation" and
    show xr_active = 0 (XRSettings.isDeviceActive read as inactive in these
    runs; the reason was not determined); the stereo configuration is visible in the 60 Hz
    pacing and in the higher GPU memory (up to about 233 MB against about 122 MB in
    the workstation-only run).
    -> Source for Table 5 and Table A2 of the paper (Section 3.3).

Note: in the headset-connected runs a few rows have an invalid gpu_ms value
(a very large number such as 5945689554.74) because the GPU counter did not
return a valid reading. These rows were excluded; the paper reports those
conditions from the other run only (marked with a dagger in Tables 5 and A2).
