using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace IaJogadora;

// Reflexo de fobia: entrou alguem ciano, banana ou coral, ela da um tranco
static class Lobby
{
    public static byte Rival = 255;
    public static bool Fugindo => Time.time < fugaAte && LobbyBehaviour.Instance != null;
    public static Vector2 Direcao;

    static float fugaAte, falaAte;
    static bool estava;
    static TextMeshPro bolha;
    static readonly Dictionary<byte, float> entrou = new();
    static readonly HashSet<byte> avaliados = new();

    static readonly string[] Falas = { "AI! {0}!", "nao, {0} nao", "credo, {0}", "sai de perto, {0}" };

    public static void Atualizar()
    {
        var eu = PlayerControl.LocalPlayer;
        var client = AmongUsClient.Instance;
        if (!Plugin.Ligada.Value || eu == null || client == null
            || LobbyBehaviour.Instance == null || client.IsGamePublic)
        {
            estava = false;
            fugaAte = falaAte = 0;
            if (bolha != null) bolha.gameObject.SetActive(false);
            return;
        }
        if (!estava) { estava = true; Rival = 255; } // lobby novo, rixa nova

        var presentes = new HashSet<byte>();
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == eu || p.Data == null || p.Data.Disconnected) continue;
            byte id = p.PlayerId;
            presentes.Add(id);
            // Espera o nome e a cor carregarem
            if (!entrou.ContainsKey(id)) entrou[id] = Time.time + 1.5f;
            if (Time.time < entrou[id] || !avaliados.Add(id)) continue;
            // So as cores de fobia: 10 ciano, 14 banana, 17 coral
            int cor = p.Data.DefaultOutfit.ColorId;
            if (cor != 10 && cor != 14 && cor != 17) continue;
            if (Rival != 255 || Random.Range(0, 100) >= Plugin.ChanceRixaLobby.Value) continue;

            Rival = id;
            // Tranco involuntario pra longe: curto e rapido
            Vector2 fuga = eu.GetTruePosition() - p.GetTruePosition();
            Direcao = (fuga.sqrMagnitude < 0.01f ? Vector2.left : fuga.normalized) * 2.5f;
            fugaAte = Time.time + 0.25f;
            Falar(eu, string.Format(Falas[Random.Range(0, Falas.Length)], p.Data.PlayerName));
        }

        // Quem saiu pode ser avaliado de novo se voltar
        foreach (var id in new List<byte>(entrou.Keys))
            if (!presentes.Contains(id))
            {
                entrou.Remove(id);
                avaliados.Remove(id);
                if (Rival == id) Rival = 255;
            }

        if (bolha != null) bolha.gameObject.SetActive(Time.time < falaAte);
    }

    static void Falar(PlayerControl eu, string frase)
    {
        if (bolha == null)
        {
            if (eu.cosmetics == null || eu.cosmetics.nameText == null) return;
            bolha = Object.Instantiate(eu.cosmetics.nameText, eu.transform);
            bolha.name = "BolhaLobby";
            bolha.alignment = TextAlignmentOptions.Bottom;
            bolha.enableWordWrapping = false;
            bolha.enableAutoSizing = false;
            bolha.fontSize = 2.8f;
            bolha.color = Color.white;
            bolha.rectTransform.pivot = new Vector2(0.5f, 0);
            bolha.transform.localPosition = new Vector3(0, 1.4f, -5);
        }
        bolha.text = "<b><mark=#000000BB> " + frase + " </mark></b>";
        bolha.gameObject.SetActive(true);
        falaAte = Time.time + 3f;
    }
}
