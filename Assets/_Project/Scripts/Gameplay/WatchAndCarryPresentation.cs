using System;
using System.Linq;
using UnityEngine;

namespace TheHunt.Gameplay
{
    public sealed class WatchAndCarryPresentation : MonoBehaviour
    {
        [SerializeField] private Transform character;
        [SerializeField] private KeyCode watchKey=KeyCode.Tab;
        private GameObject watch;
        private bool watchRaised;
        private void Start()
        {
            if(character==null)character=transform;
            Transform wrist=FindBone("left","hand")??FindBone("right","hand")??character;
            watch=GameObject.CreatePrimitive(PrimitiveType.Cylinder);watch.name="Blackthorn Brass Wristwatch";
            watch.transform.SetParent(wrist,false);watch.transform.localPosition=new Vector3(0f,.025f,0f);
            watch.transform.localRotation=Quaternion.Euler(90f,0f,0f);watch.transform.localScale=new Vector3(.075f,.018f,.075f);
            watch.GetComponent<Collider>().enabled=false;
            watch.GetComponent<Renderer>().material.color=new Color(.52f,.34f,.13f);
        }
        private void Update()
        {
            if(Input.GetKeyDown(watchKey))watchRaised=!watchRaised;
            if(watch!=null)
            {
                watch.transform.localScale=Vector3.Lerp(watch.transform.localScale,
                    watchRaised?new Vector3(.10f,.024f,.10f):new Vector3(.075f,.018f,.075f),Time.deltaTime*8f);
            }
        }
        private Transform FindBone(string side,string part)
        {
            return character.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>
                t.name.IndexOf(side,StringComparison.OrdinalIgnoreCase)>=0&&t.name.IndexOf(part,StringComparison.OrdinalIgnoreCase)>=0);
        }
    }
}