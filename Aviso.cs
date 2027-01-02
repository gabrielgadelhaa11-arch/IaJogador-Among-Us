using System.Collections.Generic;
using Hazel;
using UnityEngine;

namespace IaJogadora;

// Boas-vindas que SO a pessoa que entrou recebe
static class Aviso
{
    // O chat do jogo aceita ate 100 letras por mensagem
    static readonly string[] Mensagens =
    {
        "Chavinho Com Mods: Among Us Mas IA Controla o Chavinho",
        "É uma IA: duta sem ser Engenheiro e usa o botão. O Chavinho só controla o chat!"
    };

    static readonly HashSet<int> avisados = new();
    static readonly List<(int cliente, int parte, float quando)> fila = new();
    static int sala;

    public static void Entrou(PlayerControl quem)
    {
        int atual = AmongUsClient.Instance.GameId;
        if (atual != sala) { sala = atual; avisados.Clear(); fila.Clear(); }
        // Quem ja leu nao recebe de novo quando a sala volta pro lobby
        if (!avisados.Add(quem.OwnerId)) return;
        for (int i = 0; i < Mensagens.Length; i++)
            fila.Add((quem.OwnerId, i, Time.time + 3f + i * 3.5f));
    }

    public static void Atualizar(PlayerControl eu)
    {
        for (int i = 0; i < fila.Count; i++)
        {
            if (Time.time < fila[i].quando) continue;
            var w = AmongUsClient.Instance.StartRpcImmediately(eu.NetId, (byte)RpcCalls.SendChat,
                SendOption.Reliable, fila[i].cliente);
            w.Write(Mensagens[fila[i].parte]);
            AmongUsClient.Instance.FinishRpcImmediately(w);
            fila.RemoveAt(i);
            return;
        }
    }
}
