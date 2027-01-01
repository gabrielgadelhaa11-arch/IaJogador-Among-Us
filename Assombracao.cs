using System.Collections.Generic;
using UnityEngine;

namespace IaJogadora;

// Assombracao clonada: vira copia de alguem sem o ovo, aparece na frente, trava 2s e some
static class Assombracao
{
    static float proxima, comeco, proxTravar;
    static bool ativa, escureceu, jaFez;
    static Vector2 origem, ondeVitima;
    static PlayerControl vitima;

    public static void Nova()
    {
        ativa = escureceu = jaFez = false;
        proxima = Time.time + (Plugin.AssombracaoTeste.Value ? 15f : Random.Range(60f, 180f));
    }

    // Devolve true enquanto a assombracao esta no controle
    public static bool Atualizar(PlayerControl eu)
    {
        if (escureceu && Time.time > comeco + 4f) Acender();
        if (!ativa)
        {
            if (!Plugin.Assombrar.Value || !AmongUsClient.Instance.AmHost || eu.Data.IsDead
                || eu.inVent || Time.time < proxima || (jaFez && !Plugin.AssombracaoTeste.Value)
                || IntroCutscene.Instance != null || Sabotagem.Atual(eu) != null) return false;
            return Comecar(eu);
        }

        Cerebro.Direcao = Vector2.zero;
        // Segura a vitima no lugar por 2 segundos
        if (vitima != null && Time.time > proxTravar)
        {
            proxTravar = Time.time + 0.15f;
            vitima.NetTransform.RpcSnapTo(ondeVitima);
        }
        if (Time.time > comeco + 2f) Sumir(eu);
        return true;
    }

    static bool Comecar(PlayerControl eu)
    {
        var outros = new List<PlayerControl>();
        foreach (var p in PlayerControl.AllPlayerControls)
            if (p != eu && p.Data != null && !p.Data.IsDead && !p.Data.Disconnected && !p.inVent) outros.Add(p);
        if (outros.Count == 0) { proxima = Time.time + 5; return false; }

        // Copia a rixa; no teste, sem rixa vale qualquer um
        PlayerControl modelo = null;
        foreach (var p in outros) if (p.PlayerId == Cerebro.Rival) modelo = p;
        if (modelo == null && !Plugin.AssombracaoTeste.Value) { proxima = Time.time + 10; return false; }
        if (modelo == null) modelo = outros[Random.Range(0, outros.Count)];

        var alvos = outros.FindAll(p => p != modelo);
        vitima = alvos.Count > 0 ? alvos[Random.Range(0, alvos.Count)] : modelo;

        ativa = jaFez = true;
        comeco = Time.time;
        proxTravar = 0;
        origem = eu.transform.position;
        ondeVitima = vitima.transform.position;
        Cerebro.Vontade = "assombrando " + vitima.Data.PlayerName;
        Cerebro.Grito = "hora da visita...";
        Cerebro.GritoAte = Time.time + 2;

        ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Sabotage, (byte)SystemTypes.Electrical);
        escureceu = true;
        eu.RpcShapeshift(modelo, false); // false = sem o ovo
        // Na frente de pra onde a pessoa olha; com parede ali, vai atras
        Vector2 frente = vitima.MyPhysics.FlipX ? Vector2.left : Vector2.right;
        Vector2 lugar = ondeVitima + frente * 0.8f;
        Vector2 pe = vitima.GetTruePosition();
        if (PhysicsHelpers.AnythingBetween(pe, pe + frente * 0.9f, Constants.ShipAndObjectsMask, false))
            lugar = ondeVitima - frente * 0.8f;
        eu.NetTransform.RpcSnapTo(lugar);
        return true;
    }

    static void Sumir(PlayerControl eu)
    {
        ativa = false;
        vitima = null;
        proxima = Time.time + 25f;
        eu.RpcShapeshift(eu, false);
        eu.NetTransform.RpcSnapTo(origem);
    }

    static void Acender()
    {
        escureceu = false;
        var luz = ShipStatus.Instance.Systems[SystemTypes.Electrical].TryCast<SwitchSystem>();
        if (luz == null) return;
        for (int i = 0; i < 5; i++)
            if ((luz.ActualSwitches & (1 << i)) != (luz.ExpectedSwitches & (1 << i)))
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Electrical, (byte)i);
    }

    // Reuniao no meio: desfaz tudo na hora
    public static void Cancelar()
    {
        var eu = PlayerControl.LocalPlayer;
        if (escureceu && ShipStatus.Instance != null) Acender();
        if (!ativa || eu == null) return;
        ativa = false;
        vitima = null;
        proxima = Time.time + 40f;
        eu.RpcShapeshift(eu, false);
    }
}
