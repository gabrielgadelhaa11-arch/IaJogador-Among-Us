using System.Collections.Generic;
using UnityEngine;

namespace IaJogadora;

// A* numa grade: acha o caminho em volta das paredes
static class Caminho
{
    const float Passo = 0.35f, Raio = 0.22f;
    const int Limite = 7000, PorQuadro = 150; // calcula aos poucos pra nao travar

    static readonly Dictionary<Vector2Int, bool> livre = new();
    static readonly List<Vector2> rota = new();
    static readonly Dictionary<Vector2Int, Vector2Int> veio = new();
    static readonly Dictionary<Vector2Int, float> g = new();
    static readonly HashSet<Vector2Int> fechados = new();
    static PriorityQueue<Vector2Int, float> fila;
    static Vector2Int inicio, fim, melhor;
    static Vector2 alvoAtual;
    static float proximoCalculo;
    static int indice;

    static readonly Vector2Int[] Vizinhos =
    {
        new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
        new(1, 1), new(1, -1), new(-1, 1), new(-1, -1)
    };

    public static void Limpar()
    {
        rota.Clear();
        fila = null;
        proximoCalculo = 0;
    }

    // Outra partida
    public static void Esquecer()
    {
        livre.Clear();
        Limpar();
    }

    // Travou: marca o ponto como parede e procura outro caminho
    public static void Bloquear(Vector2 ponto)
    {
        livre[Celula(ponto)] = false;
        Limpar();
    }

    static Vector2 Mundo(Vector2Int c) => new(c.x * Passo, c.y * Passo);
    static Vector2Int Celula(Vector2 p) => new(Mathf.RoundToInt(p.x / Passo), Mathf.RoundToInt(p.y / Passo));

    static bool Livre(Vector2Int c)
    {
        if (livre.TryGetValue(c, out var ok)) return ok;
        ok = true;
        // Tudo que bloqueia o jogador no jogo (paredes, mesas, caixas...)
        int mascara = Physics2D.GetLayerCollisionMask(PlayerControl.LocalPlayer.gameObject.layer)
                      | Constants.ShipAndObjectsMask;
        foreach (var col in Physics2D.OverlapCircleAll(Mundo(c), Raio, mascara))
            if (col != null && !col.isTrigger && col.GetComponentInParent<PlayerControl>() == null
                && col.GetComponentInParent<DeadBody>() == null) { ok = false; break; }
        livre[c] = ok;
        return ok;
    }

    public static Vector2 Direcao(Vector2 pos, Vector2 destino)
    {
        bool mudou = rota.Count == 0 || Vector2.Distance(destino, alvoAtual) > 1f;
        if (fila == null && mudou && Time.time > proximoCalculo)
        {
            proximoCalculo = Time.time + 1f;
            alvoAtual = destino;
            Comecar(pos, destino);
        }
        if (fila != null) Continuar();
        while (indice < rota.Count && Vector2.Distance(pos, rota[indice]) < 0.25f) indice++;
        Vector2 ponto = indice < rota.Count ? rota[indice] : destino;
        return (ponto - pos).normalized;
    }

    public static bool PontoLivre(Vector2 ponto) => Livre(Celula(ponto));

    static float Custo(Vector2Int a, Vector2Int b) => Vector2Int.Distance(a, b);

    static void Comecar(Vector2 de, Vector2 para)
    {
        inicio = Celula(de);
        fim = Celula(para);
        melhor = inicio;
        veio.Clear();
        fechados.Clear();
        g.Clear();
        g[inicio] = 0;
        fila = new PriorityQueue<Vector2Int, float>();
        fila.Enqueue(inicio, Custo(inicio, fim));
    }

    static void Continuar()
    {
        int passos = 0;
        while (fila.Count > 0 && fechados.Count < Limite && melhor != fim)
        {
            if (passos++ >= PorQuadro) return; // continua no proximo quadro
            var atual = fila.Dequeue();
            if (!fechados.Add(atual)) continue;
            // Se o destino esta dentro de um objeto, vai no ponto mais perto
            if (Custo(atual, fim) < Custo(melhor, fim)) melhor = atual;

            foreach (var d in Vizinhos)
            {
                var n = atual + d;
                if (fechados.Contains(n) || !Livre(n)) continue;
                // Nao corta quina
                if (d.x != 0 && d.y != 0
                    && (!Livre(atual + new Vector2Int(d.x, 0)) || !Livre(atual + new Vector2Int(0, d.y)))) continue;
                float novo = g[atual] + Custo(atual, n);
                if (g.TryGetValue(n, out var velho) && velho <= novo) continue;
                g[n] = novo;
                veio[n] = atual;
                fila.Enqueue(n, novo + Custo(n, fim));
            }
        }

        rota.Clear();
        indice = 0;
        for (var c = melhor; c != inicio; c = veio[c]) rota.Add(Mundo(c));
        rota.Reverse();
        fila = null;
    }
}
