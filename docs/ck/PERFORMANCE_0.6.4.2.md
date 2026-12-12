# Performance diagnostics 0.6.4.2

Run `python tools/run-classic-acceptance.py --quick --profile` first.
Run `python tools/run-classic-acceptance.py --unity` for the standard gates.
Optional `--extreme` adds 30k/50k; `--soak --soak-minutes 5` adds five simulated minutes.
The default soak remains 180 simulated minutes. Close Unity before Unity tests.

Fixed mode restores population after each tick using initial unit templates and new stable IDs.
It measures boundary population, not uninterrupted within-tick population. Replacements can change
the workload relative to natural gameplay. Raw minimum and replacement failures are reported.
Gameplay mode allows natural losses; neither mode alone proves final acceptance.
Profile mode adds instrumentation overhead; phase totals are diagnostic, not comparable to uninstrumented timing.
The initial order processing is measured; warmup uses an independent smaller match.
All timings include population accounting, unlike the previous benchmark.

Open: detailed loss attribution, multi-faction workload, spike root causes, renderer profiling,
long-run stability, compilation and runtime validation. The 405 managed tests and prior P99 values
apply only to the 0.6.4.1 user run.
