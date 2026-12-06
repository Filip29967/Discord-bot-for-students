using System.ComponentModel;
using System.Globalization;

using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using DSharpPlus.Entities;
using Newtonsoft.Json.Linq;

namespace ProjektOI;

public class TimetableCommands
{
    
    private UsosClient usosClient;
    
    
    public TimetableCommands(UsosClient usosClient)
    {
        
        this.usosClient = usosClient;
        
    }

    [Command("timetable"), Description("Pokaż plan zajęć")]
    public async Task ExecuteTimetableAsync(
        SlashCommandContext context,
        [Description("dziś, jutro, pojutrze lub data np. 01.01.2026. Bazowo dziś.")] string? data = null,
        [Description("liczba dni od tej daty (1-7). Jeśli poda się liczbę większą niż 7 to zwraca 7 dni. Bazowo 1.")] int dni = 1)
    {
        await context.DeferResponseAsync(true);
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
            var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz).Date;

            if (!TryParseStart(data, today, out var start))
            {
                await context.RespondAsync("Wpisz date w poprawnym formacie np 01.01.2026.");
                return;
            }

            dni = Math.Clamp(dni, 1, 7);

            var end = start.AddDays(dni);

            var json = await usosClient.GetUsersDataAsync(context.User.Id, "services/tt/student", new()
            {
                ["start"] = start.ToString("yyyy-MM-dd"),
                ["days"] = dni.ToString(),
                ["fields"] =
                    "type|start_time|end_time|name|course_name|classtype_name|building_name|room_number|group_number"
            });
            var days = JArray.Parse(json)
                .Select(x => new
                {
                    Start = DateTime.Parse((string)x["start_time"]!, CultureInfo.InvariantCulture),
                    End = DateTime.Parse((string)x["end_time"]!, CultureInfo.InvariantCulture),
                    Type = (string?)x["type"] ?? "",
                    Course = (string?)x["course_name"]?["pl"] ?? (string?)x["name"]?["pl"] ?? "?",
                    ClassType = (string?)x["classtype_name"]?["pl"] ?? "",
                    Building = (string?)x["building_name"]?["pl"] ?? "",
                    Room = (string?)x["room_number"] ?? ""
                })
                .Where(x => x.Start.Date >= start && x.Start.Date < end)
                .OrderBy(x => x.Start)
                .GroupBy(x => x.Start.Date)
                .ToList();

            var title = dni == 1 //taki jakby if else, gdy dni ==1 to wykonaj co jest przed : jesli nie to po
                ? $"Plan: {start.ToString("dddd dd.MM", new CultureInfo("pl-PL"))}"
                : $"Plan: {start:dd.MM} - {end.AddDays(-1):dd.MM}";
            var embed = new DiscordEmbedBuilder().WithTitle(title).WithColor(DiscordColor.CornflowerBlue);

            foreach (var day in days)
            {
                var text = string.Join("\n", day.Select(i =>
                {
                    var kind = i.ClassType != "" ? i.ClassType : "";
                    var place = $"{i.Building} {i.Room}".Trim();
                    return $"`{i.Start:HH:mm}-{i.End:HH:mm}` {i.Course}" +
                           (kind != "" ? $" ({kind})" : "") +
                           (place != "" ? $", {place}" : "");
                }));
                if (text.Length > 1024) text = text[..1020] + "...";
                embed.AddField(day.Key.ToString("dddd dd.MM", new CultureInfo("pl-Pl")), text);
            }

            if (days.Count == 0) embed.WithDescription("Brak zajęć w tym okresie.");
            await context.RespondAsync(embed);
        }
        catch (Exception e)
        {
            Console.WriteLine($"Plan {context.User.Id}: {(e.Message.Length > 300 ? e.Message[..300] : e.Message)}");
            await context.RespondAsync("Nie udało się pobrać planu. Jeśli nie jesteś połączony, użyj /connect.");
        }


    }

    private static bool TryParseStart(string? input, DateTime today, out DateTime start)
    {
        start = today;
        var s = input?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(s) || s is "dziś" or "dzis") return true;
        if (s == "jutro") { start = today.AddDays(1); return true; }
        if (s == "pojutrze") { start = today.AddDays(2); return true; }
        if (DateTime.TryParse(s, new CultureInfo("pl-PL"), DateTimeStyles.None, out var d))
        {
            start = d.Date;
            return true;
        }
        return false;
    }
    
}