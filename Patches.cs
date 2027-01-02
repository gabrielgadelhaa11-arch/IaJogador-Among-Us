using HarmonyLib;

namespace IaJogadora;

[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.FixedUpdate))]
static class AndarPatch
{
    static bool avisou;
    static UnityEngine.Vector2 suave;

    // return false = o joystick nao roda enquanto a IA controla
    static bool Prefix(PlayerPhysics __instance)
    {
        if (!avisou) { avisou = true; Cerebro.Log.LogInfo("Gancho de andar rodando"); }
        // Afastamento no lobby, quando cisma com quem entrou
        if (__instance.AmOwner && Lobby.Fugindo)
        {
            __instance.SetNormalizedVelocity(Lobby.Direcao);
            __instance.HandleAnimation(false);
            return false;
        }
        if (!Cerebro.Ativa || !__instance.AmOwner) return true;
        var eu = PlayerControl.LocalPlayer;
        if (eu == null || eu.inVent || !eu.moveable) return true;
        // Vira aos poucos e liga a animacao de andar
        suave = Cerebro.Direcao == UnityEngine.Vector2.zero
            ? UnityEngine.Vector2.zero
            : UnityEngine.Vector2.MoveTowards(suave, Cerebro.Direcao, 6f * UnityEngine.Time.fixedDeltaTime);
        __instance.SetNormalizedVelocity(suave * Cerebro.Pressa);
        __instance.HandleAnimation(eu.Data.IsDead);
        return false;
    }
}

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
static class HudPatch
{
    static bool avisou;
    static string ultimoErro;

    // Prefix: roda mesmo se o Update do jogo der erro
    static void Prefix(HudManager __instance)
    {
        if (!avisou) { avisou = true; Cerebro.Log.LogInfo("Gancho da tela rodando"); }
        try
        {
            Cerebro.Atualizar();
            Painel.Atualizar(__instance);
            Pensamento.Atualizar();
            Lobby.Atualizar();
        }
        catch (System.Exception e)
        {
            if (e.Message == ultimoErro) return;
            ultimoErro = e.Message;
            Cerebro.Log.LogError(e.ToString());
        }
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
static class ChatPatch
{
    static void Postfix(PlayerControl __0, string __1) => Cerebro.LerChat(__0, __1);
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
static class ReuniaoPatch
{
    static void Postfix() => Cerebro.ComecouReuniao();
}
