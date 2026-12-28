using UnityEngine;
namespace TheHunt.Gameplay
{
    public sealed class PlaytestPresentationBinder : MonoBehaviour
    {
        private void Update()
        {
            var director=FindFirstObjectByType<BlackthornPlaytestDirector>();
            if(director==null)return;
            var player=director.GetLocalActor();
            if(player==null)return;
            if(player.GetComponent<WatchAndCarryPresentation>()==null)
                player.gameObject.AddComponent<WatchAndCarryPresentation>();
            Destroy(this);
        }
    }
}