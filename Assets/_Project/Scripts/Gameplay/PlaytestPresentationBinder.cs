using UnityEngine;
namespace TheHunt.Gameplay
{
    public sealed class PlaytestPresentationBinder : MonoBehaviour
    {
        private void Start()
        {
            var director=FindFirstObjectByType<BlackthornPlaytestDirector>();
            if(director==null)return;
            var actor=director.GetComponent<BlackthornPlaytestDirector>();
            var player=director.GetLocalActor();
            if(player==null)return;
            var presentation=player.gameObject.GetComponent<WatchAndCarryPresentation>();
            if(presentation==null)presentation=player.gameObject.AddComponent<WatchAndCarryPresentation>();
        }
    }
}