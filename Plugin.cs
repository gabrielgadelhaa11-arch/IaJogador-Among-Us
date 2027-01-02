using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace IaJogadora;

[BepInPlugin("ia.jogadora", "IaJogadora", "0.1.0")]
public class Plugin : BasePlugin
{
    public static ConfigEntry<bool> Ligada, Dutar, Botao, Matar;
    public static ConfigEntry<int> ChanceRixaLobby;
    public static BepInEx.Logging.ManualLogSource Registro;

    public override void Load()
    {
        Registro = Log;
        Ligada = Config.Bind("IA", "Ligada", true, "Liga a IA");
        Dutar = Config.Bind("IA", "Dutar", true, "Duta mesmo sem ser engenheiro");
        Botao = Config.Bind("IA", "Botao", true, "Aperta o botao de qualquer lugar");
        Matar = Config.Bind("IA", "Matar", true, "Mata quando for impostor");
        ChanceRixaLobby = Config.Bind("IA", "ChanceRixaLobby", 100, "Chance (0 a 100) de rixa quando entra alguem ciano, banana ou coral");
        new Harmony("ia.jogadora").PatchAll();
        Log.LogInfo("IaJogadora carregada");
    }
}
