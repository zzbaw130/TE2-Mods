namespace UnityEngine
{
    public class GameObject
    {
        public Character Character;
        public T GetComponentInParent<T>() where T:class {return Character as T;}
    }
}
public class Character
{
    public Character m_CharacterTarget;
    public void SetCharacterTarget(Character target){m_CharacterTarget=target;}
}
public class Player:Character
{
    public bool Marker;
    public int Clears;
    private void DisableTargetElement(){SetCharacterTarget(null);Marker=false;Clears++;}
}
public class TrackableUIElementsReporter {public Character CharacterOwner {get;set;}}
public class PrisonConfig {public enum ConfigType {Cooperative,Versus,Singleplayer}}
public class ConfigManager
{
    public static ConfigManager Instance=new();
    public PrisonConfig.ConfigType gameType;
    public static ConfigManager GetInstance(){return Instance;}
}
namespace TE2_Qol
{
    internal static class MultiplayerSession
    {
        internal static SessionSettings Settings=new(6,12,6,10,1,1);
        internal static bool Ready=true;
    }
}
namespace TE2_ModMenu {public enum PeerSupport {Pending,Supported,Unsupported}}
