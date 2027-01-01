using UnityEngine;

namespace IaJogadora;

// Puxa a rixa por 1 segundo. E real (todos veem) e so funciona como host
static class Possessao
{
    static float proxima, fim, passo;
    static Vector2 direcao;

    public static void Atualizar(PlayerControl eu, PlayerControl rixa)
    {
        if (!Plugin.Possuir.Value || !AmongUsClient.Instance.AmHost || eu.Data.IsDead) return;
        if (rixa == null || rixa.inVent) return;

        if (Time.time > fim)
        {
            // Comeca: precisa estar perto, e espera 30 s entre uma e outra
            if (Time.time < proxima || Vector2.Distance(eu.GetTruePosition(), rixa.GetTruePosition()) > 4f) return;
            proxima = Time.time + 30;
            fim = Time.time + 1f;
            passo = 0;
            direcao = Random.insideUnitCircle.normalized;
            Cerebro.Vontade = "agora voce e meu, " + rixa.Data.PlayerName;
        }

        if (Time.time < passo) return;
        passo = Time.time + 0.1f;
        Vector2 empurrao = direcao * 0.25f;
        // Nao joga a pessoa dentro da parede
        if (!Caminho.PontoLivre(rixa.GetTruePosition() + empurrao)) { direcao = -direcao; return; }
        rixa.NetTransform.RpcSnapTo((Vector2)rixa.transform.position + empurrao);
    }
}
