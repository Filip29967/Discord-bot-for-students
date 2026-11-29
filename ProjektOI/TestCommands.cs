using DSharpPlus.Commands;

namespace ProjektOI;

public class TestCommands
{
    [Command("pings")]
    public async Task ExecutePing(CommandContext context,string? name = null) 
    {
        if (name != null)
        {
            await context.RespondAsync($"Pong! {name}");
        }
        else
        {
            await context.RespondAsync("Pong!");
        }

    }
}