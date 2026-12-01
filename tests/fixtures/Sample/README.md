# Sample solution

One library and four test projects, one per test framework and platform, used by the integration test:

| Project | Framework | Platform | Coverage engine |
| --- | --- | --- | --- |
| `tests/XunitV2` | xUnit v2 | VSTest | coverlet.collector |
| `tests/NUnitT` | NUnit | VSTest | coverlet.collector |
| `tests/MSTestT` | MSTest | Microsoft.Testing.Platform | coverlet.MTP |
| `tests/XunitV3` | xUnit v3 | Microsoft.Testing.Platform | coverlet.MTP |

`Shop.Calc.Never` is never called, `Abs` misses one branch, `Total.get` is uncovered.

## Run the sample

Install the published [Cover tool](../../../README.md#install-and-run) and use
Bash from the Codemetr.CSharp.Cover checkout root. Copy the fixture into a
fresh temporary directory so the commands read one set of test results.

```bash
sample="$(mktemp -d)"
cp -R tests/fixtures/Sample/. "$sample/"
codemetr-csharp-cover --version
codemetr-csharp-cover doctor --root "$sample" --format text
codemetr-csharp-cover analyze --root "$sample" --below 80,60 \
  --format text --output TestResults/cover-worklist.json
```

The four test projects each pass one test. With the fixture's package versions,
the report shows 18 of 26 lines (69.2%) and 6 of 10 branch outcomes (60.0%).
The worklist contains five members and the command exits 0. The output JSON
under the sample root contains the full worklist.

## Inspect members and run the guard

These commands reuse coverage and TRX from the single run above.

```bash
evidence=(
  --reports 'TestResults/codemetr-cover/**/coverage.cobertura*.xml'
  --test-results 'TestResults/codemetr-cover/**/*.trx'
)
codemetr-csharp-cover analyze --root "$sample" "${evidence[@]}" --member Abs --format text
: > "$sample/no-changes.diff"
codemetr-csharp-cover check --root "$sample" "${evidence[@]}" --diff-file no-changes.diff \
  --format text --output TestResults/cover-report.json
```

`Abs(int)` reports 4 of 5 lines and 1 of 2 branch outcomes. The check with an
empty diff exits 0 under the default rules.

Use the following synthetic diff to measure the uncovered return statement
already present on line 9 of the sample.

```bash
cat > "$sample/uncovered.diff" <<'DIFF'
--- a/src/Lib/Calc.cs
+++ b/src/Lib/Calc.cs
@@ -8,0 +9,1 @@
+        return a;
DIFF
codemetr-csharp-cover check --root "$sample" "${evidence[@]}" --diff-file uncovered.diff --format text
```

The last check exits 1 with a `diffLineCoverage` finding and 0% changed-line
coverage. It uses the same successful test run and measures the diff supplied.
