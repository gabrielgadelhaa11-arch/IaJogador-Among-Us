using HarmonyLib;

namespace IaJogadora;

[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.FixedUpdate))]
static class AndarPatch
{
    static void Postfix(PlayerPhysics __instance)
    {
        if (!Cerebro.Ativa || !__instance.AmOwner) return;
        var eu = PlayerControl.LocalPlayer;
        if (eu == null || eu.inVent || !eu.moveable) return;
        __instance.SetNormalizedVelocity(Cerebro.Direcao);
    }
}

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
static class HudPatch
{
    static void Postfix(HudManager __instance)
    {
        Cerebro.Atualizar();
        Painel.Atualizar(__instance);
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
static class ChatPatch
{
    static void Postfix(PlayerControl __0, string __1) => Cerebro.LerChat(__0, __1);
}
