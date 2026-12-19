using UnityEngine;
namespace Stormpier {
  // Steamworks integration point. The Steamworks.NET SDK is NOT vendored
  // (Valve licence + per-app setup): drop Steamworks.NET into Assets/Plugins,
  // add STEAMWORKS to Scripting Define Symbols, set your AppId, and fill the
  // three marked calls. Until then every call is a safe no-op, so the game
  // runs identically on itch/GOG/direct builds.
  public class SteamManager : MonoBehaviour {
    public static SteamManager Instance;
    public bool Initialised{get;private set;}
    void Awake(){ Instance=this;
#if STEAMWORKS
      // Initialised = Steamworks.SteamAPI.Init();
      // if(Initialised) DontDestroyOnLoad(gameObject);
#endif
    }
    void Update(){
#if STEAMWORKS
      // if(Initialised) Steamworks.SteamAPI.RunCallbacks();
#endif
    }
    void OnDestroy(){
#if STEAMWORKS
      // if(Initialised) Steamworks.SteamAPI.Shutdown();
#endif
    }
    public static void Unlock(string achievementId){
      Debug.Log("[Steam] achievement: "+achievementId);
#if STEAMWORKS
      // if(Instance!=null&&Instance.Initialised){
      //   Steamworks.SteamUserStats.SetAchievement(achievementId);
      //   Steamworks.SteamUserStats.StoreStats(); }
#endif
    }
    public static void SubmitScore(int score){
      Debug.Log("[Steam] leaderboard score: "+score);
#if STEAMWORKS
      // Steamworks.SteamUserStats.UploadLeaderboardScore(...);
#endif
    }
  }
}
