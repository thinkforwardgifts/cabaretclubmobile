# Hostess Models (`#1–#32`) — Final Ship Record (`v12.10`)

**Version:** `v12.10` (2026-12-10)  
**Status:** FINAL (`UNITY_EXIT=0`, `[CI Gate] All Division 8 shader & bundle gates PASSED (0 errors)`)  
**Frozen Archive:** `Archive/HostessModels_v12.10/` (all `40` hostess GLBs)  
**Live Unity Path:** `Assets/Resources/HostessModels_v2/`

## Summary of Completed Work (Batch `#17–#32`)

- **#17–#20 — Kiki (`arch_h26_v2`), Ploy (`arch_h27_v2`), Tasha (`arch_h28_v2`), Yuna-Rae (`arch_h29_v2`):**
  - Rebuilt from clean `Archive/Backups_PreRiotPolish/HostessModels_v2/` sources.
  - Narrowed halter neckline (`max_x: 0.094 -> 0.030`, `z_top = 1.240`), fixed `Hair_CrownCap`, added sky-blue irises (`set_iris_color`), 3-tier necklaces, and skin tone parity.
  - Applied post-smooth bust sculpt (`+4.4 cm` forward / `+2.4 cm` lateral) and waist cinch *after* 8-pass Laplacian smoothing so silhouette fullness is preserved.
- **#21–#24 — Tsubaki (`arch_h31_v2`), Soo-Hyun (`arch_h32_v2`), Sako (`arch_h33_v2`), Xinyi (`arch_h34_v2`):**
  - Rebuilt crimson, navy, sakura-pink, and emerald kimonos with matching obis, updos, kanzashi hairpins, dark brown irises, and skin parity.
- **#25–#28 — Valentina (`arch_h16_v2`), Reina (`arch_h17_v2`), Isabela (`arch_h18_v2`), Jiwon (`arch_h19_v2`):**
  - Output GLBs: `Assets/Resources/HostessModels_v2/arch_h16_v2.glb`–`arch_h19_v2.glb`
  - Raised and compacted the bust (`Body` center `z = 1.200`, `+2.4 cm` forward / `+1.2 cm` lateral; `Dress_BardotMain` center `z = 1.196`) to match the 2D anime proportions.
  - Lifted the off-shoulder Bardot wrap (`Dress_OffShoulderBand`) up onto the shoulders/upper arms (`z = 1.242 -> 1.224`, center V-dip `z = 1.206`), filled the front armpit hollow, and restricted `Body` `UpperArm` weights strictly lateral to the shoulder joint (`ax >= 0.098`) so armpits are 100% covered with zero creases or gaps.
  - Added 3D satin fabric details (`72x52` bodice, `96x14` Bardot wrap, `roughness=0.28, metallic=0.04`): crisp underbust seam, center sternum V-ruching, diagonal waist-wrap folds, and draped Bardot wrap + sleeve cuff pleats.
- **#29–#32 — Svetlana (`arch_h11_v2`), Camila (`arch_h12_v2`), Ayaka (`arch_h13_v2`), Nadia (`arch_h14_v2`):**
  - Output GLBs: `Assets/Resources/HostessModels_v2/arch_h11_v2.glb`–`arch_h14_v2.glb`
  - Built shoulder-hugging halter gowns (`max_x: 0.118 -> 0.064`) with dual-cup bust (`+5.2 cm` forward, `+3.4 cm` lateral, `bridge=0.25`), waist cinch (`-1.2 cm`), ice-blue irises, and skin parity.
  - Added 3D satin fabric details (`64x42` grid + subsurf, `roughness=0.28, metallic=0.04`): crisp underbust seam, diagonal waist-draping folds, and radiating halter-neck satin pleats.

## Verification
- **Visual QA:** Verified across `portrait_relaxed`, `tpose_34`, `stress_raised`, and full 2D-vs-3D comparison sheet (`anime_vs_3d_ordered_2.png`).
- **Unity Build Gates:** `CabaretBuildGates.RunAllGates` passed with `UNITY_EXIT=0` and `0` errors (`[CI Gate] All Division 8 shader & bundle gates PASSED (0 errors).`).
