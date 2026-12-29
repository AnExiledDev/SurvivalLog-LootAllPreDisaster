using System;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace LootAllPreDisaster.Adapters;

/// <summary>
/// Tells the run when the character could not get to a piece of furniture. The game starts a whole run as one group
/// of actions, and ActionManager.BreakCurrentParent drops the whole group when one walk in it fails. Without this,
/// one blocked container ended the run, and a blocked first container meant nothing was looted at all. A player who
/// cancels the run goes through another call, so that never restarts it. Static because Harmony hooks are.
/// </summary>
internal static class ReachPatch
{
    private static Action<string> _log = _ => { };
    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks, Action<string> log)
    {
        _log = log;
        _hooks = hooks;

        hooks.Patch(
            typeof(ReachPatch),
            typeof(ActionManager),
            nameof(ActionManager.BreakCurrentParent),
            new[] { typeof(long), typeof(bool) },
            prefix: nameof(BeforeBreak),
            done: "blocked walks hooked: a run skips what the character cannot reach",
            consequence: "a run ends at the first thing the character cannot reach");
    }

    /// <summary>
    /// Only notes it: the game is still in the middle of the failed walk here, so the ticker lines up the rest. Runs
    /// inside the game's call; an escaping exception would reach native code.
    /// </summary>
    private static void BeforeBreak(ActionManager __instance, long __0)
    {
        try
        {
            if (__instance == null || __0 != OrderPatch.RoleId || !OrderPatch.Run.IsActive) return;

            var target = __instance.GetActionSource(__0)?.CurrentAction?.TargetId ?? 0;

            if (OrderPatch.Run.CouldNotReach(target)) _log($"could not reach {target}, skipping it");
        }
        catch (Exception ex)
        {
            _hooks?.Fail("handling a blocked walk", ex);
        }
    }
}
