# WPF Visual Baselines

This directory contains tracked WPF screenshot baselines for the repo-controlled
fixture capture set:

- `collapsed`
- `idle`
- `session-list`
- `approval`
- `question`
- `completion`
- `settings`

Generated captures still live under `artifacts/visual-baselines/current/` and
remain ignored by git. Promote a reviewed capture set with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\promote-wpf-visual-baselines.ps1
```

Compare a fresh capture set against these baselines with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\compare-wpf-visual-baselines.ps1
```

Diff images and `visual-diff-report.json` are written under
`artifacts/visual-baselines/diff/`.
