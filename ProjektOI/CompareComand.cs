using System.Text;
using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using DSharpPlus.Entities;

namespace ProjektOI;

public class CompareComand
{
    private readonly DatabaseManager _db;

    public CompareComand(DatabaseManager db)
    {
        _db = db;
    }

    [Command("porownaj")]
    public async Task ExecuteCompare(SlashCommandContext context, DiscordUser otherUser, string? data = null)
    {
        await context.DeferResponseAsync();

        DateOnly targetDate = DateOnly.FromDateTime(DateTime.Now);
        if (!string.IsNullOrWhiteSpace(data) && !DateOnly.TryParse(data, out targetDate))
        {
            await context.RespondAsync("Niepoprawny format daty. Wpisz datę w formacie RRRR-MM-DD (np. 2026-11-30).");
            return;
        }

        var myPlan = _db.GetUserTimetable(context.User.Id);
        var otherPlan = _db.GetUserTimetable(otherUser.Id);

        if (myPlan.Count == 0 || otherPlan.Count == 0)
        {
            await context.RespondAsync("Któryś z Was nie ma jeszcze zapisanego planu w bazie danych.");
            return;
        }
        var freeSlots = ScheduleComparer.FindCommonFreeTime(myPlan, otherPlan, targetDate);
        
        var sb = new StringBuilder();
        sb.AppendLine($"**Wspolny wolny czas ({targetDate:yyyy-MM-dd})** dla {context.User.Mention} i {otherUser.Mention}:");

        bool hasAnySlot = false;
        foreach (var slot in freeSlots)
        {
            var duration = slot.Koniec - slot.Poczatek;
            if (duration.TotalMinutes >= 15)
            {
                hasAnySlot = true;
                sb.AppendLine($"• **{slot.Poczatek:HH:mm} – {slot.Koniec:HH:mm}** ({(int)duration.TotalHours}h {duration.Minutes}min)");
            }
        }

        if (!hasAnySlot)
        {
            await context.RespondAsync($"W dniu **{targetDate:yyyy-MM-dd}** nie macie żadnego wspólnego okienka dłuższego niż 15 minut.");
            return;
        }

        await context.RespondAsync(sb.ToString());
    }
}