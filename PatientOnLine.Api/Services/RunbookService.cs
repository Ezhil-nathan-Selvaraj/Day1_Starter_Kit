namespace PatientOnLine.Api.Services;

public record RunbookMatch(string Title, string File, int Score, string Excerpt);

public class RunbookService
{
    private readonly string _folder;
    public RunbookService(IWebHostEnvironment env)
        => _folder = Path.Combine(env.ContentRootPath, "Runbooks");

    public RunbookMatch? Search(string query)
    {
        if (!Directory.Exists(_folder)) return null;
        var terms = query.ToLowerInvariant()
            .Split(new[]{' ', ',', '.', ';'}, StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length > 3).Distinct().ToArray();

        RunbookMatch? best = null;
        foreach (var file in Directory.GetFiles(_folder, "*.md"))
        {
            var text = File.ReadAllText(file);
            var lower = text.ToLowerInvariant();
            var score = terms.Count(t => lower.Contains(t));
            if (score == 0) continue;
            var title = text.Split('\n')[0].Trim('#', ' ', '\r');
            var excerpt = string.Join(" ", text.Split('\n').Skip(1)).Trim();
            if (excerpt.Length > 220) excerpt = excerpt[..220];
            var match = new RunbookMatch(title, Path.GetFileName(file), score, excerpt);
            if (best == null || match.Score > best.Score) best = match;
        }
        return best;
    }
}
