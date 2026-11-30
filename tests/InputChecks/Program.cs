using TE2_BetterKBM;
using System;
using System.Reflection;
using TE2_Qol;
using TE2_ModMenu;
class Program {
 static int count;
 static void Check(bool v,string n){count++;if(!v)throw new Exception(n);}
 static object Call(object o,string n,params object[] a){return o.GetType().GetMethod(n,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,a);}
 static void Main(){Consumption();Maps();Gestures();ConversationPages();Console.WriteLine("PASS "+count+" HUD consumption / self-menu input checks");}
 static void ConversationPages(){
  var native=new[]{"information","gift"};
  var pages=NpcPagePolicy.Compose(native,null,"pocket");
  Check(string.Join(",",pages)=="information,gift,pocket","native profile and gift precede pocket");
  Check(native.Length==2&&native[0]=="information"&&native[1]=="gift","native source list unchanged");
  Check(string.Join(",",NpcPagePolicy.Compose(new[]{"quest"},native,"pocket"))=="quest,information,gift,pocket","quest page retained with native profile and gift");
  Check(string.Join(",",NpcPagePolicy.Compose(new[]{"information","gift"},new[]{"information","gift"},"pocket"))=="information,gift,pocket","common pages not duplicated");
  Check(string.Join(",",NpcPagePolicy.Compose(new[]{"information","pocket","gift"},null,"pocket"))=="information,gift,pocket","pocket appended exactly once");
  Check(string.Join(",",NpcPagePolicy.Compose(new[]{"trade","information","gift"},null,"pocket"))=="trade,information,gift,pocket","merchant trade page stays first when pocket is appended");
  Check(NpcPagePolicy.DefaultIndex(false,0,3)==0,"merchant defaults to native trade tab");
  Check(NpcPagePolicy.DefaultIndex(false,1,3)==1,"quest defaults to native task tab");
  Check(NpcPagePolicy.DefaultIndex(true,0,2)==2,"ordinary NPC defaults to pocket instead of profile");
  Check(string.Join(",",NpcPagePolicy.Compose<string>(null,native,"pocket"))=="information,gift,pocket","missing quest group retains profile pages");
  Check(string.Join(",",NpcPagePolicy.Compose<string>(null,null,"pocket"))=="pocket","empty native set still has pocket");
  Check(NpcPagePolicy.Compose(native,null,"pocket")[0]==native[0],"native default index remains valid");
 }
 static void Consumption(){
  var p=new Player();var hand=new Item{m_NetView=new NetView{viewID=2}};p.held=hand;var food=new Item();p.m_ItemContainer.items.Add(food);
  food.effect=()=>Check(food.owner==p&&p.held==hand,"current player owner without hand swap");
  Check(HudItemUse.TryUse(p,food),"food used");Check(food.owner==null&&food.uses==1&&p.held==hand,"restore null owner");
  food.canUse=false;Check(!HudItemUse.TryUse(p,food)&&food.owner==null&&food.uses==1,"native rejection restores owner");food.canUse=true;
  food.effect=()=>{throw new InvalidOperationException("native failure");};try{HudItemUse.TryUse(p,food);throw new Exception("no throw");}catch(InvalidOperationException){}
  Check(food.owner==null&&p.held==hand,"native exception restores owner");
  food.effect=null;food.m_ItemData.consumable=false;Check(!HudItemUse.TryUse(p,food),"tools ignored");food.m_ItemData.consumable=true;
  food.immediate=false;Check(!HudItemUse.TryUse(p,food),"non-immediate ignored");food.immediate=true;
  p.input=false;Check(!HudItemUse.TryUse(p,food),"native input lock");p.input=true;
  p.Allowed(new ItemData{m_ItemDataID=99});Check(!HudItemUse.TryUse(p,food),"tutorial restriction");p.Allowed(null);
  var other=new Character();food.effect=()=>food.owner=other;Check(HudItemUse.TryUse(p,food)&&food.owner==other,"do not undo owner transfer");
  food.owner=null;food.effect=()=>{food.m_ItemData=new ItemData();food.owner=other;};Check(HudItemUse.TryUse(p,food)&&food.owner==other,"do not mutate recycled item");
  p.m_ItemContainer.items.Clear();Check(!HudItemUse.TryUse(p,food),"unowned ignored");
  hand.owner=p;hand.effect=()=>Check(hand.owner==p,"hand user");Check(HudItemUse.TryUse(p,hand)&&hand.ownerChanges==0,"held consumable no owner writes");
 }
 static void Maps(){
  foreach(var name in new[]{"Move_Horizontal","Move_Vertical","Walk"})Check(MenuControlPolicy.MovementAction(name),"movement allowed");
  foreach(var name in new[]{"Attack","Block","Use","Interact","UI_Horizontal",null,"walk"})Check(!MenuControlPolicy.MovementAction(name),"other action rejected");
  for(int bits=0;bits<1024;bits++){
   bool[] v=new bool[10];for(int j=0;j<10;j++)v[j]=(bits&(1<<j))!=0;
   bool expected=bits==((1<<0)|(1<<1)|(1<<2)|(1<<3)|(1<<4)|(1<<9));
   Check(MenuControlPolicy.CanMove(v[0],v[1],v[2],v[3],v[4],v[5],v[6],v[7],v[8],v[9])==expected,"scope matrix");
  }
 }
 static void Gestures(){
  foreach(var t in new[]{0f,.03f,.1f,.1999f}){Check(HudClickPolicy.IsClick(t),"RMB below 200ms uses");}
  foreach(var t in new[]{.2f,.21f,.4f,1f}){Check(!HudClickPolicy.IsClick(t),"RMB 200ms and above never uses");}
  var g=new DiscardGesture();g.Begin();Check(g.Step(false,true,true,.1f,.5f)==DiscardGestureResult.ShortClick,"short consumes");
  g.Begin();Check(g.Step(true,false,true,.5f,.5f)==DiscardGestureResult.Drop,"hold drops");Check(g.Step(false,true,true,0,.5f)==DiscardGestureResult.None,"no consume after drop");
  g.Begin();g.Step(true,false,false,.1f,.5f);Check(g.Step(false,true,true,0,.5f)==DiscardGestureResult.None,"target change cancels use");
 }
}
