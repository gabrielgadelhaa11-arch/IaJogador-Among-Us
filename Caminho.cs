using System.Collections.Generic;
using UnityEngine;

namespace IaJogadora;

// A* numa grade: acha o caminho em volta das paredes
static class Caminho
{
    const float Passo = 0.35f, Raio = 0.22f;
    const int Limite = 9000;

    static readonly Dictionary<Vector2Int, bool> livre = new();
    static readonly List<Vector2> rota = new();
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
        proximoCalculo = 0;
    }

    // Chamar quando comeca outra partida ou quando ela trava (porta fechada)
    public static void Esquecer()
    {
        livre.Clear();
        Limpar();
    }

    static Vector2 Mundo(Vector2Int c) => new(c.x * Passo, c.y * Passo);
    static Vector2Int Celula(Vector2 p) => new(Mathf.RoundToInt(p.x / Passo), Mathf.RoundToInt(p.y / Passo));

    static bool Livre(Vector2Int c)
    {
        if (livre.TryGetValue(c, out var ok)) return ok;
        ok = true;
        foreach (var col in Physics2D.OverlapCircleAll(Mundo(c), Raio, Constants.ShipAndObjectsMask))
            if (col != null && !col.isTrigger) { ok = false; break; }
        livre[c] = ok;
        return ok;
    }

    public static Vector2 Direcao(Vector2 pos, Vector2 destino)
    {
        // Recalcula se o destino mudou, sem passar de 1 vez a cada 0,7 s
        bool mudou = rota.Count == 0 || Vector2.Distance(destino, alvoAtual) > 1f;
        if (mudou && Time.time > proximoCalculo)
        {
            proximoCalculo = Time.time + 0.7f;
            alvoAtual = destino;
            Calcular(pos, destino);
        }
        while (indice < rota.Count && Vector2.Distance(pos, rota[indice]) < 0.25f) indice++;
        Vector2 ponto = indice < rota.Count ? rota[indice] : destino;
        return (ponto - pos).normalized;
    }

    static float Custo(Vector2Int a, Vector2Int b) => Vector2Int.Distance(a, b);

    static void Calcular(Vector2 de, Vector2 para)
    {
        rota.Clear();
        indice = 0;
        var inicio = Celula(de);
        var fim = Celula(para);
        var fila = new PriorityQueue<Vector2Int, float>();
        var veio = new Dictionary<Vector2Int, Vector2Int>();
        var g = new Dictionary<Vector2Int, float> { [inicio] = 0 };
        var fechados = new HashSet<Vector2Int>();
        var melhor = inicio;
        fila.Enqueue(inicio, Custo(inicio, fim));

        while (fila.Count > 0 && fechados.Count < Limite)
        {
            var atual = fila.Dequeue();
            if (!fechados.Add(atual)) continue;
            // Se o destino esta dentro de um objeto, vai no ponto mais perto
            if (Custo(atual, fim) < Custo(melhor, fim)) melhor = atual;
            if (atual == fim) break;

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

        for (var c = melhor; c != inicio; c = veio[c]) rota.Add(Mundo(c));
        rota.Reverse();
    }
}
