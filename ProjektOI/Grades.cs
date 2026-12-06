using DSharpPlus;
using Newtonsoft.Json.Linq;

namespace ProjektOI;

public class 
    Grades
{
    private readonly DatabaseManager databaseManager;
    private readonly UsosClient usosClient;
    private readonly DiscordClient discordClient;
    private readonly Dictionary<string, string> courseNames = new();

    public Grades(DatabaseManager databaseManager, UsosClient usosClient, DiscordClient discordClient)
    {
        this.databaseManager = databaseManager;
        this.usosClient = usosClient;
        this.discordClient = discordClient;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            foreach (var user in databaseManager.SelectAllUsers())
            {
                try { await CheckUserAsync(user); }
                catch (Exception e)
                {
                    var m = e.Message;
                    Console.WriteLine($"Oceny {user}: {(m.Length > 300 ? m[..300] : m)}");
                }
            }
            await Task.Delay(TimeSpan.FromMinutes(7), cancellationToken);
        }
    }

    private async Task CheckUserAsync(ulong discordID)
    {
        bool firstRun = !databaseManager.IsGradeInitialized(discordID);
        var json = await usosClient.GetUsersDataAsync(discordID, "services/grades/terms2", new()
        {
            ["term_ids"] = TermIds(),
            ["fields"] = "value_symbol|passes|value_description|exam_id|exam_session_number|comment|date_modified"
        });

        if (JToken.Parse(json) is not JObject terms) return;

        foreach (var term in terms.Properties())
        {
            if (term.Value is not JObject courses) continue;

            foreach (var courseProp in courses.Properties())
            {
                if (courseProp.Value is not JObject course) continue;

                var found = new List<JObject>();
                CollectGrades(course["course_grades"], found);
                if (course["course_units_grades"] is JObject units)
                    foreach (var unit in units.Properties())
                        CollectGrades(unit.Value, found);

                foreach (var grade in found)
                    await HandleGradeAsync(discordID, courseProp.Name, grade, firstRun);
            }
        }

        if (firstRun) databaseManager.SetFinalGradeInitialized(discordID);
    }

    private async Task HandleGradeAsync(ulong discordID, string courseId, JObject grade, bool firstRun)
    {
        long? examId = (long?)grade["exam_id"];
        long? session = (long?)grade["exam_session_number"];
        if (examId == null || session == null) return;

        string? symbol = (string?)grade["value_symbol"];
        string? comment = (string?)grade["comment"];
        string? modified = (string?)grade["date_modified"];

        var old = databaseManager.GetFinalGrade(discordID, examId.Value, session.Value);
        if (old.exists && old.symbol == symbol && old.comment == comment && old.dateModified == modified)
            return;

        if (!firstRun)
        {
            string course = await GetCourseNameAsync(discordID, courseId);
            string desc = (string?)grade["value_description"]?["pl"] ?? symbol ?? "?";
            var msg = $"{(old.exists ? "Zmiana oceny końcowej" : "Nowa ocena końcowa")} z przedmiotu {course}: {desc}";
            if (!string.IsNullOrWhiteSpace(comment)) msg += $"\nKomentarz: {comment}";

            var user = await discordClient.GetUserAsync(discordID);
            var dm = await user.CreateDmChannelAsync();
            await dm.SendMessageAsync(msg);
        }
        databaseManager.SaveFinalGrade(discordID, examId.Value, session.Value, symbol, comment, modified, courseId);
    }

    private async Task<string> GetCourseNameAsync(ulong discordID, string courseId)
    {
        if (courseNames.TryGetValue(courseId, out var cached)) return cached;
        try
        {
            var json = await usosClient.GetUsersDataAsync(discordID, "services/courses/course", new()
            {
                ["course_id"] = courseId,
                ["fields"] = "name"
            });
            var name = (string?)JObject.Parse(json)["name"]?["pl"];
            if (name != null)
            {
                courseNames[courseId] = name;
                return name;
            }
        }
        catch (Exception e)
        {
            var m = e.Message;
            Console.WriteLine($"Nazwa przedmiotu {courseId}: {(m.Length > 200 ? m[..200] : m)}");
        }
        return courseId;
    }

    private static void CollectGrades(JToken? token, List<JObject> result)
    {
        if (token is JArray array)
        {
            foreach (var item in array) CollectGrades(item, result);
        }
        else if (token is JObject obj)
        {
            if (obj["exam_id"] != null) result.Add(obj);
            else foreach (var prop in obj.Properties()) CollectGrades(prop.Value, result);
        }
    }

    private static string TermIds()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
        int ay = now.Month >= 10 ? now.Year : now.Year - 1;
        return string.Join("|", new[]
        {
            $"{ay}/{ay + 1}-Z", $"{ay}/{ay + 1}-L",
            $"{ay - 1}/{ay}-Z", $"{ay - 1}/{ay}-L"
        });
    }
}