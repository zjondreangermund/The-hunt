using System;
using System.Linq;
using UnityEngine;

namespace TheHunt.Gameplay
{
    public sealed class WatchAndCarryPresentation : MonoBehaviour
    {
        [SerializeField] private Transform character;
        [SerializeField] private KeyCode watchKey=KeyCode.Tab;
        [SerializeField] private KeyCode carryKey=KeyCode.G;
        private GameObject watch;
        private GameObject supply;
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
            if(Input.GetKeyDown(carryKey))ToggleSupply();
            if(watch!=null)
            {
                watch.transform.localScale=Vector3.Lerp(watch.transform.localScale,
                    watchRaised?new Vector3(.10f,.024f,.10f):new Vector3(.075f,.018f,.075f),Time.deltaTime*8f);
            }
        }
        private void ToggleSupply()
        {
            if(supply!=null){Destroy(supply);supply=null;return;}
            Transform hand=FindBone("right","hand")??character;
            supply=GameObject.CreatePrimitive(PrimitiveType.Cube);supply.name="Visible carried supply bundle";
            supply.transform.SetParent(hand,false);supply.transform.localPosition=new Vector3(.08f,-.1f,.22f);
            supply.transform.localRotation=Quaternion.Euler(8f,0f,8f);supply.transform.localScale=new Vector3(.26f,.2f,.2f);
            supply.GetComponent<Collider>().enabled=false;supply.GetComponent<Renderer>().material.color=new Color(.36f,.22f,.11f);
        }
        private Transform FindBone(string side,string part)
        {
            return character.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>
                t.name.IndexOf(side,StringComparison.OrdinalIgnoreCase)>=0&&t.name.IndexOf(part,StringComparison.OrdinalIgnoreCase)>=0);
        }
    }
}