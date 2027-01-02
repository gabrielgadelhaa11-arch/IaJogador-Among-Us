using TMPro;
using UnityEngine;

namespace IaJogadora;

static class Painel
{
    static TextMeshPro texto;

    public static void Atualizar(HudManager hud)
    {
        if (PlayerControl.LocalPlayer == null) { if (texto != null) texto.gameObject.SetActive(false); return; }
        if (texto == null)
        {
            if (hud.KillButton == null || hud.KillButton.cooldownTimerText == null) return;
            texto = Object.Instantiate(hud.KillButton.cooldownTimerText, hud.transform);
            texto.name = "PainelIA";
            texto.alignment = TextAlignmentOptions.TopLeft;
            texto.enableAutoSizing = false;
            texto.enableWordWrapping = false;
            texto.fontSize = 2.1f;
            texto.color = Color.white;
            texto.rectTransform.pivot = new Vector2(0, 1);
            texto.rectTransform.sizeDelta = new Vector2(4, 2);
        }
        texto.gameObject.SetActive(true);
        // Vermelho = fobia, laranja = raiva normal
        texto.color = Cerebro.Fobia != null ? new Color(1f, 0.2f, 0.2f)
            : Cerebro.Raiva >= 60 ? new Color(1f, 0.65f, 0.2f) : Color.white;
        var cam = Camera.main;
        float x = -cam.orthographicSize * cam.aspect + 0.3f;
        texto.transform.localPosition = new Vector3(x, 1.3f, -20);
        // No lobby: desligada, ate um banana aparecer
        if (LobbyBehaviour.Instance != null)
        {
            if (!Lobby.Banana) { texto.text = "IA desligada"; return; }
            texto.color = new Color(1f, 0.2f, 0.2f);
            texto.text = $"<b>IA: BANANAFOBIA</b>\nRixa: {Cerebro.Nome(Lobby.Rival)}\n{Lobby.FalasBanana[0]}";
            return;
        }
        if (!Cerebro.Ativa) { texto.text = "IA parada: " + Cerebro.Motivo; return; }
        texto.text = $"<b>IA: {Cerebro.Humor()}</b>\n{Cerebro.Vontade}\n{Cerebro.EstadoCarimbo()}" +
                     $"Raiva {Barra(Cerebro.Raiva)}\nMedo {Barra(Cerebro.Medo)}\n" +
                     $"Tédio {Barra(Cerebro.Tedio)}\nCaos {Barra(Cerebro.Caos)}\n" +
                     $"Rixa: {Cerebro.Nome(Cerebro.Rival)}\nChat: {Cerebro.Resumo}";
    }

    static string Barra(float v)
    {
        int n = Mathf.Clamp(Mathf.RoundToInt(v / 10f), 0, 10);
        return new string('|', n) + "<alpha=#33>" + new string('|', 10 - n) + "<alpha=#FF>";
    }
}
