# ZplStuff verification run

- Result: **FAILED**
- Started (UTC): 20261205-102150-919
- Finished (UTC): 2026-12-05T10:21:51.8826009Z
- Commit tested: 5f29c02ea95f6006d8fe5d95d72178914e937981
- Branch: main
- .NET SDK: 10.0.401
- Node.js: v22.11.0
- Test result files (.trx): 0
- Coverage reports (Cobertura): 0
- Command: scripts/verify.ps1 (restore, licence audit, build, tests and coverage)
- Full console output: verify-output.txt
- Raw test and coverage results: TestEvidence/

## Failure

FAIL: app.js is missing expected editor safety behaviour: if(previewWasPending)void render()

## Warning

No TRX result file was produced. Check the console output for the stage that stopped.

## Warning

No Cobertura coverage report was produced. Coverage was not verified.
