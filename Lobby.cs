using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace IaJogadora;

// Reflexo de fobia no lobby privado. Banana e o pior odio de todos
static class Lobby
{
    public static byte Rival = 255;
    public static bool Banana; // cismou com um banana no lobby
    public static bool Fugindo => Time.time < fugaAte && LobbyBehaviour.Instance != null;
    public static Vector2 Direcao;

    static float fugaAte, falaAte;
    static bool estava;
    static Vector2 ultima;
    static TextMeshPro bolha;
    static readonly Dictionary<byte, float> entrou = new();
    static readonly HashSet<byte> avaliados = new();

    static readonly string[] Falas = { "AI! {0}!", "nao, {0} nao", "credo, {0}", "sai de perto, {0}" };
    public static readonly string[] FalasBanana =
    {
        "Banana copiaram os amarelos.. canalhas", "amarelo original so eu",
        "falsificado. FALSIFICADO", "banana e amarelo de feira"
    };

    // Aviso pra quem entra (o chat aceita ate 100 letras por mensagem)
    static readonly string[] Aviso =
    {
        "Chavinho Com Mods: Among Us Mas IA Controla o Chavinho",
        "A IA anda, vota, aperta o botao, reporta e duta mesmo SEM ser Engenheiro.",
        "Ela mata se for impostora e as vezes atravessa parede. Chavinho so controla o chat!"
    };
    static int proximaLinha = -1;
    static float mandarEm;
    static bool chegouMais;

    static void Avisar(PlayerControl eu)
    {
        if (proximaLinha < 0 || Time.time < mandarEm) return;
        eu.RpcSendChat(Aviso[proximaLinha++]);
        mandarEm = Time.time + 3.5f;
        if (proximaLinha < Aviso.Length) return;
        // Entrou alguem no meio do aviso: manda de novo pra essa pessoa
        proximaLinha = chegouMais ? 0 : -1;
        chegouMais = false;
        mandarEm = Time.time + 6f;
    }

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
        if (!estava) // lobby novo, rixa nova
        {
            estava = true;
            Rival = 255;
            Banana = false;
            entrou.Clear();
            avaliados.Clear();
            proximaLinha = -1;
            chegouMais = false;
        }

        var presentes = new HashSet<byte>();
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == eu || p.Data == null || p.Data.Disconnected) continue;
            byte id = p.PlayerId;
            presentes.Add(id);
            // Espera o nome e a cor carregarem
            if (!entrou.ContainsKey(id)) entrou[id] = Time.time + 1.5f;
            if (Time.time < entrou[id]) continue;

            int cor = p.Data.DefaultOutfit.ColorId; // 10 ciano, 14 banana, 17 coral
            bool primeira = avaliados.Add(id);
            if (primeira) Aviso.Entrou(p);
            if (primeira)
            {
                if (proximaLinha < 0) { proximaLinha = 0; mandarEm = Time.time + 3f; }
                else if (proximaLinha > 0) chegouMais = true;
            }
            // Banana passa na frente de tudo, sempre (ate trocando de cor depois)
            if (cor == 14 && !Banana)
            {
                Banana = true;
                Rival = id;
                Correr(eu, p);
                Falar(eu, FalasBanana[0]);
            }
            else if (primeira && (cor == 10 || cor == 17) && Rival == 255
                     && Random.Range(0, 100) < Plugin.ChanceRixaLobby.Value)
            {
                Rival = id;
                Correr(eu, p);
                Falar(eu, string.Format(Falas[Random.Range(0, Falas.Length)], p.Data.PlayerName));
            }
            // A banana trocou de cor
            if (Banana && Rival == id && cor != 14) { Banana = false; Rival = 255; }
        }

        // Quem saiu pode ser avaliado de novo se voltar
        foreach (var id in new List<byte>(entrou.Keys))
            if (!presentes.Contains(id))
            {
                entrou.Remove(id);
                avaliados.Remove(id);
                if (Rival == id) { Rival = 255; Banana = false; }
            }

        Avisar(eu);
        Aviso.Atualizar(eu);
        if (Fugindo) Vigiar(eu);
        if (bolha != null) bolha.gameObject.SetActive(Time.time < falaAte);
    }

    static bool Parede(Vector2 de, Vector2 ate) =>
        PhysicsHelpers.AnythingBetween(de, ate, Constants.ShipAndObjectsMask, false);

    // Corre em velocidade normal pro lado com mais espaco livre, longe da pessoa
    static void Correr(PlayerControl eu, PlayerControl de)
    {
        Vector2 pos = eu.GetTruePosition();
        Vector2 longe = (pos - de.GetTruePosition()).normalized;
        float melhor = -1;
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            if (Vector2.Dot(dir, longe) < 0) continue;
            float livre = 0;
            while (livre < 10 && !Parede(pos, pos + dir * (livre + 0.5f))) livre += 0.5f;
            if (livre > melhor) { melhor = livre; Direcao = dir; }
        }
        ultima = pos;
        fugaAte = Time.time + 5;
    }

    // Para na parede ou se o servidor puxar de volta
    static void Vigiar(PlayerControl eu)
    {
        Vector2 pos = eu.GetTruePosition();
        Vector2 andou = pos - ultima;
        if (Parede(pos, pos + Direcao * 0.4f) || andou.magnitude > 1f || Vector2.Dot(andou, Direcao) < -0.2f)
            fugaAte = 0;
        ultima = pos;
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
        falaAte = Time.time + 4f;
    }
}
