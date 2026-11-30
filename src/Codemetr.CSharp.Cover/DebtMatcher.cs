namespace Codemetr.CSharp.Cover;

/// <summary>Matches current violations of baselinable rules against recorded debt.</summary>
internal static class DebtMatcher
{
    const double Epsilon = GuardText.Epsilon;

    // Same multiset matching as codemetr-csharp: worst current against worst recorded per key.
    public static IEnumerable<Finding> Match(List<Finding> current, CoverBaseline? baseline, HashSet<string> measured, GuardInput input,
        CoverageModel model, List<StaleEntry> stale)
    {
        var recorded = (baseline?.Debt ?? []).Where(d => measured.Contains(d.File) || input.Complete).ToLookup(d => d.Key, StringComparer.Ordinal);
        var result = new List<Finding>();
        foreach (var group in current.GroupBy(f => f.Key, StringComparer.Ordinal))
        {
            var higherWorse = CoverRuleIds.HigherIsWorse(group.First().Rule);
            var now = (higherWorse ? group.OrderByDescending(f => f.Value) : group.OrderBy(f => f.Value)).ToArray();
            var before = (higherWorse ? recorded[group.Key].OrderByDescending(d => d.Value) : recorded[group.Key].OrderBy(d => d.Value)).ToArray();
            var matched = Math.Min(now.Length, before.Length);
            var direction = higherWorse ? 1 : -1;
            for (var index = 0; index < matched; index++)
            {
                var finding = now[index];
                var entry = before[index];
                var value = finding.Value!.Value;
                var orientedValue = direction * value;
                var orientedBaseline = direction * entry.Value;
                var status = orientedValue > orientedBaseline + Epsilon ? Finding.Worsened : Finding.Baselined;
                result.Add(finding with { Status = status, BaselineValue = entry.Value });
                if (orientedValue < orientedBaseline - Epsilon)
                    stale.Add(Stale(entry, value, "Recorded violation improved; run 'codemetr-csharp-cover baseline' to tighten it."));
            }
            result.AddRange(now.Skip(matched));
            foreach (var gone in before.Skip(matched))
                stale.Add(Stale(gone, null, "Recorded violation is fixed; run 'codemetr-csharp-cover baseline' to remove it."));
        }
        var violated = current.Select(f => f.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var entry in recorded.Where(group => !violated.Contains(group.Key)).SelectMany(group => group))
        {
            // A recorded member that is not measured in this run is not proven fixed.
            var exists = model.Members.Any(m => m.Member.Type == entry.Type && (entry.Member is null || m.Member.Name == entry.Member))
                || (entry.Member is null && model.Types.Any(t => t.Type.FullName == entry.Type));
            // In a complete run a member that is gone everywhere was removed; code hidden in unmeasured files is not.
            if (exists || (input.Complete && !input.DeclaredInUnmeasuredCode(entry.Type)))
                stale.Add(Stale(entry, null, "Recorded violation is fixed; run 'codemetr-csharp-cover baseline' to remove it."));
        }
        return result;
    }

    static StaleEntry Stale(DebtEntry entry, double? value, string message) => new(entry.Rule, entry.Type, entry.Member, entry.File, entry.Value, value, message);
}
