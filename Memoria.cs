using System.Collections.Generic;
using UnityEngine;

namespace IaJogadora;

// Lembra por onde ela passou, pra te ajudar na reuniao
static class Memoria
{
    static readonly List<string> salas = new();
    static readonly List<string> vistos = new();
    static float proxima;
    static bool avisou;

    public static void Limpar()
    {
        salas.Clear();
        vistos.Clear();
        avisou = false;
    }

    public static void Anotar(PlayerControl eu)
    {
        if (Time.time < proxima || eu.inVent) return;
        proxima = Time.time + 0.5f;
        Vector2 pos = eu.GetTruePosition();
        foreach (var sala in ShipStatus.Instance.AllRooms)
        {
            if (sala.roomArea == null || !sala.roomArea.OverlapPoint(pos)) continue;
            string nome = TranslationController.Instance.GetString(sala.RoomId);
            if (salas.Count == 0 || salas[salas.Count - 1] != nome)
            {
                salas.Add(nome);
                vistos.Clear();
                if (salas.Count > 3) salas.RemoveAt(0);
            }
            foreach (var p in PlayerControl.AllPlayerControls)
                if (p != eu && p.Data != null && !p.Data.IsDead && !p.inVent
                    && Vector2.Distance(pos, p.GetTruePosition()) < 3f && !vistos.Contains(p.Data.PlayerName))
                    vistos.Add(p.Data.PlayerName);
            return;
        }
    }

    static bool Perguntou(string texto)
    {
        string t = texto.Replace('ê', 'e').Replace('á', 'a');
        bool onde = t.Contains("onde") || t.Contains("cade") || t.Contains("qual sala");
        bool quem = t.Contains("tava") || t.Contains("estava") || t.Contains("vc") || t.Contains("voce")
                    || t.Contains(" tu") || t.Contains("qual sala");
        return onde && quem;
    }

    // So voce ve esse aviso, ninguem mais recebe
    public static void Avisar(PlayerControl eu, string texto)
    {
        if (avisou || salas.Count == 0 || !Perguntou(texto)) return;
        avisou = true;
        string msg = "(so voce ve) Voce passou por: " + string.Join(" > ", salas)
                     + ". Na ultima, viu: " + (vistos.Count == 0 ? "ninguem" : string.Join(", ", vistos));
        HudManager.Instance.Chat.AddChat(eu, msg, false);
    }
}
