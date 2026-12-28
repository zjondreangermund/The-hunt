using UnityEngine;

namespace TheHunt.Gameplay
{
    [RequireComponent(typeof(Renderer))]
    public sealed class BoatSystemVisual : MonoBehaviour
    {
        [SerializeField] private BoatExtractionMatch match;
        [SerializeField] private BoatSystem system;
        private Renderer target;
        private Material runtimeMaterial;
        private void Awake(){target=GetComponent<Renderer>();runtimeMaterial=target.material;}
        private void Update()
        {
            if(match==null)return;
            var state=match.Systems;
            for(int i=0;i<state.Count;i++)
            {
                if(state[i].system!=system)continue;
                Color c=state[i].state==BoatPartState.Secured?new Color(.22f,.58f,.34f):
                    state[i].state==BoatPartState.Installed?new Color(.72f,.57f,.25f):
                    state[i].state==BoatPartState.Damaged?new Color(.65f,.22f,.16f):new Color(.25f,.23f,.20f);
                runtimeMaterial.color=c;
                transform.localScale=state[i].state==BoatPartState.Missing?new Vector3(.45f,.16f,.45f):
                    state[i].state==BoatPartState.Damaged?new Vector3(.42f,.12f,.42f):new Vector3(.5f,.22f,.5f);
                return;
            }
        }
    }
}