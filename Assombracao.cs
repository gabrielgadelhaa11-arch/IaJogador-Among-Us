using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using Random = UnityEngine.Random;

namespace IaJogadora;

// Assombracao clonada: copia o visual, aparece na frente, trava e escurece 2s e some
static class Assombracao
{
    const float Duracao = 2f;
    static float proxima, comeco;
    static bool ativa, jaFez;
    static Vector2 origem;
    static PlayerControl vitima;
    static int cor;
    static string chapeu, roupa, visor, nome;

    public static void Nova()
    {
        ativa = jaFez = false;
        proxima = Time.time + (Plugin.AssombracaoTeste.Value ? 15f : Random.Range(60f, 180f));
    }

    // Devolve true enquanto a assombracao esta no controle
    public static bool Atualizar(PlayerControl eu)
    {
        if (!ativa)
        {
            if (!Plugin.Assombrar.Value || !AmongUsClient.Instance.AmHost || eu.Data.IsDead
                || eu.inVent || !eu.moveable || Time.time < proxima
                || (jaFez && !Plugin.AssombracaoTeste.Value) || Sabotagem.Atual(eu) != null) return false;
            return Comecar(eu);
        }

        Cerebro.Direcao = Vector2.zero; // fica parada encarando
        if (Time.time > comeco + Duracao) Sumir(eu, true);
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
        origem = eu.transform.position;
        Cerebro.Vontade = "assombrando " + vitima.Data.PlayerName;
        Cerebro.Grito = "hora da visita...";
        Cerebro.GritoAte = Time.time + Duracao;

        // Guarda o meu visual e copia o do modelo (todo mundo ve)
        var meu = eu.Data.DefaultOutfit;
        cor = meu.ColorId;
        chapeu = meu.HatId;
        roupa = meu.SkinId;
        visor = meu.VisorId;
        nome = meu.PlayerName;
        var dele = modelo.Data.DefaultOutfit;
        Vestir(eu, dele.ColorId, dele.HatId, dele.SkinId, dele.VisorId, dele.PlayerName);

        // Na frente de pra onde a pessoa olha; com parede ali, vai atras
        Vector2 onde = vitima.transform.position;
        Vector2 frente = vitima.MyPhysics.FlipX ? Vector2.left : Vector2.right;
        Vector2 pe = vitima.GetTruePosition();
        bool parede = PhysicsHelpers.AnythingBetween(pe, pe + frente * 0.9f, Constants.ShipAndObjectsMask, false);
        eu.NetTransform.RpcSnapTo(parede ? onde - frente * 0.8f : onde + frente * 0.8f);

        Efeito(vitima, true);
        return true;
    }

    static void Vestir(PlayerControl eu, int novaCor, string h, string s, string v, string n)
    {
        eu.RpcSetColor((byte)novaCor);
        eu.RpcSetHat(h);
        eu.RpcSetSkin(s);
        eu.RpcSetVisor(v);
        eu.RpcSetName(n);
    }

    // Manda opcoes diferentes SO pra vitima: visao 0.5x e parada
    static void Efeito(PlayerControl alvo, bool ligar)
    {
        if (alvo == null || alvo.Data == null || alvo.AmOwner) return;
        var opcoes = GameOptionsManager.Instance.CurrentGameOptions;
        float crew = opcoes.GetFloat(FloatOptionNames.CrewLightMod);
        float imp = opcoes.GetFloat(FloatOptionNames.ImpostorLightMod);
        float vel = opcoes.GetFloat(FloatOptionNames.PlayerSpeedMod);
        try
        {
            if (ligar)
            {
                opcoes.SetFloat(FloatOptionNames.CrewLightMod, crew * 0.5f);
                opcoes.SetFloat(FloatOptionNames.ImpostorLightMod, imp * 0.5f);
                opcoes.SetFloat(FloatOptionNames.PlayerSpeedMod, 0.0001f);
            }

            int indice = -1;
            var partes = GameManager.Instance.LogicComponents;
            for (int i = 0; i < partes.Count; i++)
                if (partes[i].TryCast<LogicOptions>() != null) indice = i;
            if (indice < 0) return;

            var w = MessageWriter.Get(SendOption.Reliable);
            w.StartMessage(6); // mensagem so pra um jogador
            w.Write(AmongUsClient.Instance.GameId);
            w.WritePacked(alvo.OwnerId);
            w.StartMessage(1);
            w.WritePacked(GameManager.Instance.NetId);
            w.StartMessage((byte)indice);
            w.WriteBytesAndSize(GameOptionsManager.Instance.gameOptionsFactory.ToBytes(opcoes, false));
            w.EndMessage();
            w.EndMessage();
            w.EndMessage();
            AmongUsClient.Instance.SendOrDisconnect(w);
            w.Recycle();
        }
        catch (Exception e)
        {
            Cerebro.Log.LogError("Efeito da assombracao falhou: " + e);
        }
        finally
        {
            opcoes.SetFloat(FloatOptionNames.CrewLightMod, crew);
            opcoes.SetFloat(FloatOptionNames.ImpostorLightMod, imp);
            opcoes.SetFloat(FloatOptionNames.PlayerSpeedMod, vel);
        }
    }

    static void Sumir(PlayerControl eu, bool voltar)
    {
        ativa = false;
        proxima = Time.time + 25f;
        Efeito(vitima, false);
        vitima = null;
        Vestir(eu, cor, chapeu, roupa, visor, nome);
        if (voltar) eu.NetTransform.RpcSnapTo(origem);
    }

    // Reuniao no meio: desfaz tudo na hora
    public static void Cancelar()
    {
        var eu = PlayerControl.LocalPlayer;
        if (ativa && eu != null) Sumir(eu, false);
    }
}
