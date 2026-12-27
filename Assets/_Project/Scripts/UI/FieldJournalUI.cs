using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using TheHunt.Gameplay;

namespace TheHunt.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class FieldJournalUI : MonoBehaviour
    {
        [SerializeField] private BoatExtractionMatch match;
        [SerializeField] private int localParticipantIndex;
        [SerializeField] private KeyCode journalKey=KeyCode.J;
        [SerializeField] private KeyCode watchKey=KeyCode.Tab;
        private UIDocument document;
        private VisualElement root,panel,pageContent;
        private string currentPage="OBJECTIVES";
        private bool open;
        private void Awake(){document=GetComponent<UIDocument>();}
        private void Start(){Build();SetOpen(false);}
        private void Update()
        {
            if(Input.GetKeyDown(journalKey)){if(open&&currentPage=="OBJECTIVES")SetOpen(false);else{currentPage="OBJECTIVES";SetOpen(true);}}
            if(Input.GetKeyDown(watchKey)){if(open&&currentPage=="MAP")SetOpen(false);else{currentPage="MAP";SetOpen(true);}}
            if(Input.GetKeyDown(KeyCode.Escape)&&open)SetOpen(false);
            if(open&&match!=null)RefreshPage();
        }
        private void Build()
        {
            root=document.rootVisualElement;root.Clear();root.style.flexGrow=1;root.style.justifyContent=Justify.Center;root.style.alignItems=Align.Center;
            panel=new VisualElement();panel.style.width=new Length(88,LengthUnit.Percent);panel.style.maxWidth=1040;panel.style.height=new Length(84,LengthUnit.Percent);
            panel.style.flexDirection=FlexDirection.Row;panel.style.backgroundColor=new Color(.075f,.055f,.04f,.98f);
            panel.style.borderTopLeftRadius=12;panel.style.borderTopRightRadius=12;panel.style.borderBottomLeftRadius=12;panel.style.borderBottomRightRadius=12;
            panel.style.borderLeftWidth=3;panel.style.borderRightWidth=3;panel.style.borderTopWidth=3;panel.style.borderBottomWidth=3;
            panel.style.borderLeftColor=new Color(.39f,.27f,.15f);panel.style.borderRightColor=new Color(.39f,.27f,.15f);
            panel.style.borderTopColor=new Color(.56f,.40f,.23f);panel.style.borderBottomColor=new Color(.25f,.17f,.10f);root.Add(panel);
            var spine=new VisualElement();spine.style.width=12;spine.style.backgroundColor=new Color(.19f,.12f,.07f);panel.Add(spine);
            var sidebar=new VisualElement();sidebar.style.width=190;sidebar.style.paddingTop=24;sidebar.style.paddingLeft=18;sidebar.style.paddingRight=14;panel.Add(sidebar);
            Label(sidebar,"BLACKTHORN",12,new Color(.78f,.58f,.32f),true);Label(sidebar,"FIELD JOURNAL",22,new Color(.91f,.84f,.68f),true);
            Label(sidebar,"PERSONAL RECORD • 01",9,new Color(.53f,.47f,.37f),false);
            Nav(sidebar,"OBJECTIVES");Nav(sidebar,"MAP");Nav(sidebar,"CLUES");Nav(sidebar,"ROLES");
            var right=new VisualElement();right.style.flexGrow=1;right.style.paddingLeft=28;right.style.paddingRight=28;right.style.paddingTop=24;right.style.paddingBottom=20;panel.Add(right);
            var top=new VisualElement();top.style.flexDirection=FlexDirection.Row;top.style.justifyContent=Justify.SpaceBetween;right.Add(top);
            Label(top,"FIELD NOTES   /   BLACKTHORN RIVER",10,new Color(.70f,.57f,.39f),true);
            var close=new Button(()=>SetOpen(false)){text="CLOSE  ×"};close.style.backgroundColor=new Color(.22f,.15f,.10f);close.style.color=new Color(.92f,.84f,.68f);top.Add(close);
            pageContent=new VisualElement();pageContent.style.flexGrow=1;pageContent.style.marginTop=18;right.Add(pageContent);
            Label(right,"J  JOURNAL     •     TAB  WATCH MAP     •     ESC  CLOSE",10,new Color(.52f,.47f,.39f),false);
        }
        private void Nav(VisualElement parent,string page)
        {
            var b=new Button(()=>{currentPage=page;RefreshPage();}){text=page};b.style.marginTop=18;b.style.height=38;
            b.style.unityTextAlign=TextAnchor.MiddleLeft;b.style.backgroundColor=new Color(.16f,.12f,.08f);b.style.color=new Color(.86f,.78f,.62f);
            b.style.borderLeftWidth=2;b.style.borderLeftColor=new Color(.58f,.39f,.20f);parent.Add(b);
        }
        private void Label(VisualElement parent,string value,int size,Color color,bool bold)
        {
            var l=new Label(value);l.style.fontSize=size;l.style.color=color;l.style.unityFontStyleAndWeight=bold?FontStyle.Bold:FontStyle.Normal;
            l.style.whiteSpace=WhiteSpace.Normal;l.style.marginBottom=7;parent.Add(l);
        }
        private void SetOpen(bool value){open=value;panel.style.display=value?DisplayStyle.Flex:DisplayStyle.None;if(value)RefreshPage();}
        private void RefreshPage()
        {
            if(pageContent==null)return;pageContent.Clear();
            if(match==null){Label(pageContent,"JOURNAL NOT CONNECTED",22,Color.white,true);return;}
            if(currentPage=="OBJECTIVES")Objectives();else if(currentPage=="MAP")Map();else if(currentPage=="CLUES")Clues();else Roles();
        }
        private void Objectives()
        {
            Label(pageContent,"The Last Crossing",30,new Color(.94f,.86f,.69f),true);
            Label(pageContent,"The river is our only way out. Make the boat seaworthy before the village falls.",14,new Color(.74f,.68f,.57f),false);
            foreach(var s in match.Systems)
            {
                var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.justifyContent=Justify.SpaceBetween;
                row.style.paddingTop=10;row.style.paddingBottom=10;row.style.borderBottomWidth=1;row.style.borderBottomColor=new Color(.25f,.20f,.14f);pageContent.Add(row);
                Label(row,s.system.ToString().ToUpperInvariant(),13,new Color(.90f,.82f,.65f),true);
                Label(row,s.state.ToString().ToUpperInvariant()+"  "+s.installedMaterials+"/"+s.requiredMaterials,11,s.state==BoatPartState.Secured?new Color(.48f,.78f,.55f):new Color(.83f,.66f,.40f),true);
            }
            Label(pageContent,"YOUR SUPPLIES: "+match.GetMaterialCount(localParticipantIndex)+" MATERIALS",13,new Color(.85f,.78f,.63f),true);
            Label(pageContent,"All five systems must be repaired and secured before anyone can escape.",12,new Color(.69f,.63f,.52f),false);
        }
        private void Map()
        {
            Label(pageContent,"Pocket map of Blackthorn",26,new Color(.94f,.86f,.69f),true);
            Label(pageContent,"A field sketch. These are landmarks, not live player positions.",12,new Color(.72f,.66f,.54f),false);
            var map=new VisualElement();map.style.flexGrow=1;map.style.backgroundColor=new Color(.48f,.39f,.26f);map.style.borderTopLeftRadius=8;map.style.borderTopRightRadius=8;
            map.style.borderBottomLeftRadius=8;map.style.borderBottomRightRadius=8;map.style.paddingTop=14;map.style.paddingLeft=14;map.style.paddingRight=14;pageContent.Add(map);
            Label(map,"N ↑                       BLACKTHORN WOOD",11,new Color(.16f,.13f,.09f),true);
            Label(map,"     ✦ CHURCH              OLD MILL",14,new Color(.18f,.14f,.09f),true);
            Label(map,"             VILLAGE SQUARE",15,new Color(.15f,.12f,.08f),true);
            Label(map," TAVERN       BLACKSMITH       MARKET",12,new Color(.18f,.14f,.09f),true);
            Label(map,"                  ↓ RIVER TRACK",13,new Color(.18f,.14f,.09f),true);
            Label(map,"~~~~~~~~~~~~~~~ RIVER ~~~~~~~~~~~~~~~",16,new Color(.12f,.22f,.24f),true);
            Label(map,"              ⚑ BOAT LANDING",14,new Color(.12f,.18f,.14f),true);
        }
        private void Clues()
        {
            Label(pageContent,"Collected evidence",26,new Color(.94f,.86f,.69f),true);
            var clues=match.Evidence.Where(e=>e.isPublic).ToList();
            if(clues.Count==0)Label(pageContent,"No confirmed clues yet. Inspect damaged equipment and suspicious caches.",14,new Color(.72f,.66f,.54f),false);
            foreach(var c in clues){Label(pageContent,c.title,15,new Color(.91f,.78f,.53f),true);Label(pageContent,c.description,12,new Color(.72f,.66f,.54f),false);}
        }
        private void Roles()
        {
            Label(pageContent,"A note on suspicion",26,new Color(.94f,.86f,.69f),true);
            Label(pageContent,"STATUS: "+(match.IsAlive(localParticipantIndex)?"ALIVE":"GHOST"),14,new Color(.83f,.72f,.53f),true);
            Label(pageContent,"Watch who carries supplies, who volunteers for repairs, and who is alone near damaged systems. A helpful face is not proof of innocence.",14,new Color(.74f,.68f,.57f),false);
        }
    }
}