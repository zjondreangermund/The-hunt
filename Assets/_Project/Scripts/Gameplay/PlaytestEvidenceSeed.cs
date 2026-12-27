using System.Collections;
using UnityEngine;
namespace TheHunt.Gameplay
{
    public sealed class PlaytestEvidenceSeed : MonoBehaviour
    {
        [SerializeField] private BoatExtractionMatch match;
        private IEnumerator Start()
        {
            yield return null;
            if(match==null)match=GetComponent<BoatExtractionMatch>();
            if(match!=null && match.Evidence.Count==0)
                match.AddEvidence(HuntEvidenceType.MissingMaterials,"Crate forced open",
                    "The lid was pried up from the inside. Muddy marks lead toward the river landing.",new Vector3(7f,.3f,-8f),false);
        }
        public void Seed(BoatExtractionMatch state){match=state;}
    }
}