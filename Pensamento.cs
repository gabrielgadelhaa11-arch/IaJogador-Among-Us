using TMPro;
using UnityEngine;

namespace IaJogadora;

// Bolhinha com a imaginacao dela (so aparece pra voce)
static class Pensamento
{
    static TextMeshPro bolha;
    static float proxima, some;

    static readonly string[] Geral =
    {
        "sera que pato vota?", "dutos... dutos...", "o duto e minha casa", "so mais um dutinho", "e se eu for uma geladeira", "queria um pastel", "o duto me chamou",
        "sou o protagonista", "esqueci o que eu ia fazer", "imagina um gato de capacete",
        "esse botao parece gostoso", "sera que o chao e lava?", "plano perfeito... qual era?"
    };

    static readonly string[] NomesCores = { "vermelho", "azul", "verde", "rosa", "laranja", "amarelo", "preto",
        "branco", "roxo", "marrom", "ciano", "lima", "vinho", "rose", "banana", "cinza", "bege", "coral" };

    static string NomeCor(int cor) => cor >= 0 && cor < NomesCores.Length ? NomesCores[cor] : "estranho";

    static string Frase()
    {
        string rival = Cerebro.Rival == 255 ? "alguem" : Cerebro.Nome(Cerebro.Rival);
        // Ameacas personalizadas quando a rixa ta viva
        var info = Cerebro.Rival == 255 ? null : GameData.Instance.GetPlayerById(Cerebro.Rival);
        if (info != null && !info.IsDead && (Cerebro.Humor().StartsWith("CIANOFOBIA") || Random.value < 0.5f))
            return Random.value < 0.5f
                ? "Chegou sua hora " + info.PlayerName
                : "Vou te matar " + NomeCor(info.DefaultOutfit.ColorId);

        string[] lista = Cerebro.Humor().Split(" (")[0] switch
        {
            "CIANOFOBIA" => new[] { "Vou Te Matar " + rival, "CIANO.", "ciano nao. CIANO NAO", "sumam com o ciano", rival + "... seu ciano" },
            "COM RAIVA" => new[] { rival + " me paga", "grrrr", "vou virar a mesa" },
            "com medo" => new[] { "ouvi um barulho", "mamae...", "nao olha pra tras" },
            "paranoica" => new[] { rival + " ta me seguindo?", "todo mundo e sus", "ate a parede e sus" },
            "feliz" => new[] { "la la la", "amo essa nave", "dia lindo no espaco" },
            "carente" => new[] { "alguem brinca comigo", "me notem", "quero um abraco" },
            "vingativa" => new[] { "anotei seu nome, " + rival, "a vinganca vem", "hehe..." },
            "preguicosa" => new[] { "zzz", "task? depois", "que sono" },
            "curiosa" => new[] { "o que tem ali?", "e se apertar?", "hmmm..." },
            _ => Geral
        };
        if (Random.value < 0.4f && !Cerebro.Humor().StartsWith("CIANO")) lista = Geral;
        return lista[Random.Range(0, lista.Length)];
    }

    public static void Atualizar()
    {
        var eu = PlayerControl.LocalPlayer;
        if (!Cerebro.Ativa || eu == null || eu.inVent)
        {
            if (bolha != null) bolha.gameObject.SetActive(false);
            return;
        }
        if (bolha == null)
        {
            if (eu.cosmetics == null || eu.cosmetics.nameText == null) return;
            bolha = Object.Instantiate(eu.cosmetics.nameText, eu.transform);
            bolha.name = "BolhaIA";
            bolha.alignment = TextAlignmentOptions.Bottom;
            bolha.enableWordWrapping = false;
            bolha.enableAutoSizing = false;
            bolha.fontSize = 2.8f;
            bolha.color = Color.white;
            bolha.rectTransform.pivot = new Vector2(0.5f, 0);
        }
        bolha.transform.localPosition = new Vector3(0, 1.4f, -5);
        if (Time.time > proxima)
        {
            proxima = Time.time + Random.Range(6f, 8f);
            some = Time.time + 5.5f;
            bolha.text = "<b><mark=#000000BB> " + Frase() + " </mark></b>\n<size=70%>o</size>\n<size=50%>o</size>";
        }
        bolha.gameObject.SetActive(Time.time < some);
    }
}
