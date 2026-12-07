using System.Text.Json;
using System.Text.RegularExpressions;
using TE2_Qol;
using TE2_ModMenu;
if(args.Length==1&&args[0]=="--input-prompts"){MapPromptChecks.Run();return;}
int count=0;
void Check(bool value,string name){if(!value)throw new Exception(name);count++;}
using var manifest=JsonDocument.Parse(File.ReadAllText(args[0]));LocalizationApi.Strings=manifest.RootElement.GetProperty("localization").GetProperty("strings").Clone();
using(var native=JsonDocument.Parse(File.ReadAllText(args[1])))foreach(var row in native.RootElement.EnumerateArray()){
 var langs=row.GetProperty("languages").EnumerateArray().Select(v=>v.GetString()).ToArray();
 Localization.Native[row.GetProperty("tag").GetString()]=new(){{"en",row.GetProperty("en").GetString()},{"zh",row.GetProperty("zh").GetString()},{"ja",langs.Length>7?langs[7]:null},{"ko",langs.Length>8?langs[8]:null}};
}
foreach(var entry in LocalizationApi.Strings.EnumerateObject()){
 Check(entry.Value.TryGetProperty("en",out var en)&&entry.Value.TryGetProperty("zh-CN",out _),"bilingual key "+entry.Name);
 var english=entry.Value.GetProperty("en").GetString();var chinese=entry.Value.GetProperty("zh-CN").GetString();
 string Args(string s)=>string.Join(",",Regex.Matches(s,@"(?<!\{)\{([0-9]+)").Select(m=>m.Groups[1].Value).Distinct().Order());
 Check(Args(english)==Args(chinese),"placeholder parity "+entry.Name);
 foreach(var lang in new[]{Localization.GameSupportedLanguages.Chinese,Localization.GameSupportedLanguages.English}){
  Localization.LanguageOverride=lang;var rendered=QolText.F(entry.Name,1,2,3,4);Check(!rendered.Contains("M:")&&!rendered.Contains("{0}"),"rendered text "+entry.Name+lang);
 }
}
Localization.LanguageOverride=Localization.GameSupportedLanguages.Chinese;
Check(QolText.DeskName("Alex")=="Alex 的工作台","native Chinese owner template");
Check(QolText.Owned("Text.Desk.HiddenCompartment","Alex")=="隐藏隔间 · Alex","native compartment title");
Check(QolText.Collect("线 0/1")=="获取 线 0/1","native collection objective");
Localization.LanguageOverride=Localization.GameSupportedLanguages.English;
Check(QolText.DeskName("Alex")=="Alex's Desk","native English owner template");
Check(QolText.Collect("Piece of String 0/1")=="Get the Piece of String 0/1","native English collection");
Localization.LanguageOverride=Localization.GameSupportedLanguages.Korean;
Check(QolText.N("Text.Desk.HiddenCompartment")=="Hidden Compartment","empty native language falls back to English");
Check(QolText.T("Tracking.NotFound")=="Not found yet","custom untranslated language falls back to English");
Localization.LanguageOverride=Localization.GameSupportedLanguages.Chinese;
Check(ItemKnowledgeIndex.Label(ItemSource.Inmate)=="囚犯口袋","Chinese inmate pocket source joins without punctuation");
Check(ItemKnowledgeIndex.Label(ItemSource.Guard)=="守卫口袋","Chinese guard pocket source joins without punctuation");
Check(!ItemKnowledgeIndex.Describe(ItemSource.Level|ItemSource.Solitary|ItemSource.Inmate|ItemSource.Guard).Contains("·"),"source compound labels omit middle dots");
Check(QolText.Owned("Text.Looting.Pockets","Alex")=="口袋 · Alex","tracking-style ownership separator preserved");
Localization.LanguageOverride=Localization.GameSupportedLanguages.English;
Check(ItemKnowledgeIndex.Label(ItemSource.Inmate)=="Inmates Pockets","English source keeps word boundary");
var six=new[]{ItemSource.MedicalDesk,ItemSource.MaintenanceDesk,ItemSource.ContrabandDesk,ItemSource.Desk,ItemSource.InmateDesk,ItemSource.GuardDesk};
for(int mask=0;mask<64;mask++){
 var idx=new ItemKnowledgeIndex();for(int i=0;i<6;i++)idx.AddDesk(six[i],(mask&(1<<i))!=0?new[]{368,368}:Array.Empty<int>());
 Check(idx.AllDesks(368)==(mask==63),"all six coverage mask "+mask);
 Check(!idx.AllDesks(999),"unseen item never universal "+mask);
}
var partial=new ItemKnowledgeIndex();foreach(var type in six)partial.AddDesk(type,new[]{368});partial.AddDesk(ItemSource.Desk,Array.Empty<int>());
Check(!partial.AllDesks(368),"one exceptional desk prevents universal label");
var missing=new ItemKnowledgeIndex();foreach(var type in six.Take(5))missing.AddDesk(type,new[]{368});Check(!missing.AllDesks(368),"absent sixth category cannot claim all six");
var zero=SpawnSourcePolicy.Possible(null,null,new[]{new LootGroupDefinition{Weight=0,Items=new[]{368}}},6,4,true,null,null,null);Check(zero.Count==0,"zero weight cannot spawn");
var unreachable=SpawnSourcePolicy.Possible(null,null,new[]{new LootGroupDefinition{Weight=100,Items=new[]{1}},new LootGroupDefinition{Weight=50,Items=new[]{368}}},6,4,true,null,null,null);Check(!unreachable.Contains(368),"unreachable pool after 100 excluded");
Check(!SpawnSourcePolicy.Possible(null,null,new[]{new LootGroupDefinition{Weight=100,Items=new[]{368}}},0,4,true,null,null,null).Contains(368),"zero capacity excluded");
Check(!SpawnSourcePolicy.Possible(null,null,new[]{new LootGroupDefinition{Weight=100,Items=new[]{368}}},6,0,true,null,null,null).Contains(368),"zero draws excluded");
Check(!SpawnSourcePolicy.Possible(null,null,new[]{new LootGroupDefinition{Weight=100,Items=new[]{368}}},6,4,false,null,null,null).Contains(368),"disabled refresh excluded");
Check(!SpawnSourcePolicy.Possible(new[]{368},null,null,6,4,true,id=>false,null,null).Contains(368),"map-disallowed item excluded");
Check(!SpawnSourcePolicy.Possible(null,null,new[]{new LootGroupDefinition{Weight=100,Items=new[]{368}}},6,4,true,null,new(){368},null).Contains(368),"zero maximum cap excluded");
Check(SpawnSourcePolicy.Possible(null,new[]{368},null,6,0,false,null,new(){368},null).Contains(368),"native tracked items retain their protected source");
Check(SpawnSourcePolicy.Possible(null,null,null,6,0,false,null,null,new[]{368}).Contains(368),"native minimum top-up adds possible desk source");
ItemData item=new(){m_ItemDataID=368,m_ItemLocalizationTag="Text.Item.String",name="String_ItemData"};
void Reset(){ItemContainerManager.Instance=new();RoomManager.Instance=new();ItemManager.Instance=new();ItemManager.Instance.Items[368]=item;CraftManager.Instance=new();VendorManager.Instance=new();InteractiveObjectManager.Instance=new();ItemKnowledgeCatalog.Invalidate();Localization.LanguageOverride=Localization.GameSupportedLanguages.Chinese;}
ItemContainer Desk(ItemSource type,bool has=true){var c=new ItemContainer();c.Desk=new();
 c.m_ContainerType=type==ItemSource.InmateDesk?ItemContainer.ItemContainerType.DeskInmate:type==ItemSource.GuardDesk?ItemContainer.ItemContainerType.DeskGuard:ItemContainer.ItemContainerType.Desk;
 c.Desk.m_DeskNameOverrideTag=type==ItemSource.MedicalDesk?"Text.Desk.MedicDesk":type==ItemSource.MaintenanceDesk?"Text.Desk.MaintenanceDesk":type==ItemSource.ContrabandDesk?"Text.Desk.ContrabandDesk":"Text.Desk.UnownedDesk";
 if(has){c.m_RandomGroups.Add(new(){m_Items=new(){item}});c.m_RandomPercentages=new[]{100};}
 ItemContainerManager.Instance.Add(c);return c;}
Reset();foreach(var type in six)Desk(type,type==ItemSource.MedicalDesk);
Check(ItemKnowledgeCatalog.Get(368).Sources=="医疗工作台","current map only medical pool qualifies");
Desk(ItemSource.Desk);Desk(ItemSource.Desk,false);ItemKnowledgeCatalog.Invalidate();
var desc=ItemKnowledgeCatalog.Get(368).Sources;Check(desc.Contains("医疗工作台")&&desc.Contains("无主工作台")&&!desc.Contains("（部分）")&&!desc.Contains("所有工作台"),"ordinary source shown without revealing instance coverage");
Localization.LanguageOverride=Localization.GameSupportedLanguages.English;desc=ItemKnowledgeCatalog.Get(368).Sources;
Check(desc.Contains("Medic Desk")&&desc.Contains("Unowned Desk")&&!desc.Contains("(some)")&&!desc.Contains("医疗"),"cached description follows language without rebuilding scene");
Reset();foreach(var type in six)Desk(type);Check(ItemKnowledgeCatalog.Get(368).Sources=="所有工作台","all eligible instances in all six types");
var extra=Desk(ItemSource.Desk,false);ItemKnowledgeCatalog.Invalidate();Check(ItemKnowledgeCatalog.Get(368).Sources!="所有工作台","different pool on second instance defeats all");
extra.gameObject.activeInHierarchy=false;ItemKnowledgeCatalog.Invalidate();Check(ItemKnowledgeCatalog.Get(368).Sources=="所有工作台","inactive scene object not treated as a current source");
Reset();var playerDesk=Desk(ItemSource.MedicalDesk);playerDesk.Desk.Owner=new Player();Check(ItemKnowledgeCatalog.Get(368).Sources=="暂无已知来源","player desk excluded");
Reset();var noSpawn=Desk(ItemSource.MedicalDesk);ItemManager.Instance.Items.Clear();Check(ItemKnowledgeCatalog.Get(368).Sources=="暂无已知来源","actual ItemManager availability required");
Reset();var altered=Desk(ItemSource.MedicalDesk);Check(ItemKnowledgeCatalog.Get(368).Sources=="医疗工作台","initial active config");altered.m_RandomPercentages=new[]{0};ItemKnowledgeCatalog.Invalidate();Check(ItemKnowledgeCatalog.Get(368).Sources=="暂无已知来源","current config override replaces cached source");
Reset();var roomDesk=Desk(ItemSource.Desk);roomDesk.Desk.m_DeskNameOverrideTag=null;RoomManager.Instance.Rooms[0]=new(){location=RoomBlob.eLocation.Infirmary};Check(ItemKnowledgeCatalog.Get(368).Sources=="医疗工作台","room identity classifies desk without override tag");
Reset();foreach(var type in six)Desk(type,false);ItemContainerManager.Instance.m_SpawnItemLimits=new(){m_ItemLimits=new(){new(){m_Item=item,m_Min=1,m_Max=2}}};Check(ItemKnowledgeCatalog.Get(368).Sources=="所有工作台","native global minimum may top-up any desk type");
Reset();Desk(ItemSource.MedicalDesk);ItemContainerManager.Instance.m_SpawnItemLimits=new(){m_ItemLimits=new(){new(){m_Item=item,m_Min=0,m_Max=0}}};Check(ItemKnowledgeCatalog.Get(368).Sources=="暂无已知来源","native zero maximum removes random desk source");
Reset();ItemContainer multiplayerOnly=null;using(var fixture=JsonDocument.Parse(File.ReadAllText(args[2])))foreach(var d in fixture.RootElement.GetProperty("desks").EnumerateArray()){
 var type=(ItemContainer.ItemContainerType)d.GetProperty("type").GetInt32();var c=new ItemContainer{m_ContainerType=type,m_MaxSize=d.GetProperty("capacity").GetInt32(),m_NumberFromGroups=d.GetProperty("draws").GetInt32(),Desk=new(){m_DeskNameOverrideTag=d.GetProperty("tag").GetString()}};
 ItemData Data(int id){if(!ItemManager.Instance.Items.TryGetValue(id,out var v))ItemManager.Instance.Items[id]=v=new(){m_ItemDataID=id,m_ItemLocalizationTag="id"+id,name="id"+id};return v;}
 c.m_StartingItems=d.GetProperty("initial").EnumerateArray().Select(v=>Data(v.GetInt32())).ToList();c.m_TrackedItems=d.GetProperty("tracked").EnumerateArray().Select(v=>Data(v.GetInt32())).ToList();
 foreach(var g in d.GetProperty("groups").EnumerateArray())c.m_RandomGroups.Add(new(){m_Items=g.GetProperty("items").EnumerateArray().Select(v=>Data(v.GetInt32())).ToList()});
 c.m_RandomPercentages=d.GetProperty("groups").EnumerateArray().Select(g=>g.GetProperty("weight").GetInt32()).ToArray();ItemContainerManager.Instance.Add(c);if(d.GetProperty("multiplayerOnly").GetBoolean())multiplayerOnly=c;
}
ItemKnowledgeCatalog.Invalidate();desc=ItemKnowledgeCatalog.Get(368).Sources;
Check(desc.Contains("医疗工作台")&&desc.Contains("无主工作台")&&!desc.Contains("（部分）")&&!desc.Contains("所有工作台")&&!desc.Contains("维护工作台")&&!desc.Contains("守卫工作台"),"shipped Royal prison string pools retain medical and specific multiplayer desk, exclude other desk types");
Check(multiplayerOnly!=null,"Royal multiplayer-only desk identified from map hierarchy");
multiplayerOnly.gameObject.activeInHierarchy=false;ItemKnowledgeCatalog.Invalidate();var solo=ItemKnowledgeCatalog.Get(368).Sources;
Check(solo=="医疗工作台","Royal single player excludes inactive multiplayer-only desk");
Reset();
ItemSpecificDetails.ReadItems.Clear();
for(int id=400;id<490;id++)ItemManager.Instance.Items[id]=new(){m_ItemDataID=id,name="item"+id,m_ItemLocalizationTag="item"+id};
RoomManager.Instance.Ready=false;ItemKnowledgeCatalog.Tick();
Check(ItemSpecificDetails.ReadItems.Count==0,"catalog waits for room data before warming");
RoomManager.Instance.Ready=true;ItemKnowledgeCatalog.Tick();
Check(ItemSpecificDetails.ReadItems.Count<ItemManager.Instance.Items.Count,"first update does not warm every item");
for(int i=0;i<250;i++)ItemKnowledgeCatalog.Tick();
Check(ItemSpecificDetails.ReadItems.SetEquals(ItemManager.Instance.Items.Values),"all allowed item details and properties are warmed without opening a tooltip");
var cached=ItemKnowledgeCatalog.Get(401);
var properties=ItemKnowledgeCatalog.Properties(ItemManager.Instance.Items[401]);
Check(ReferenceEquals(properties,ItemKnowledgeCatalog.Properties(ItemManager.Instance.Items[401])),"tooltip uses the cached native item properties");
ItemKnowledgeCatalog.ContainerChanged(new ItemContainer{Owner=new Player()});
ItemKnowledgeCatalog.ContainerChanged(new ItemContainer{m_ContainerType=ItemContainer.ItemContainerType.Desk,Desk=new(){Owner=new Player()}});
Check(ReferenceEquals(cached,ItemKnowledgeCatalog.Get(401)),"player backpacks and desks leave the warm catalog intact");
var added=Desk(ItemSource.MedicalDesk);
ItemKnowledgeCatalog.ContainerChanged(added);
ItemKnowledgeCatalog.Tick();
Check(ItemKnowledgeCatalog.Get(368).Sources=="医疗工作台","early tooltip after source invalidation still sees the completed new index");
Check(!ReferenceEquals(cached,ItemKnowledgeCatalog.Get(401)),"eligible source registration discards stale details");
Localization.LanguageOverride=Localization.GameSupportedLanguages.English;Localization.Raise();
Check(ItemKnowledgeCatalog.Get(368).Sources==ItemKnowledgeIndex.Label(ItemSource.MedicalDesk),"language change rematerializes current sources in the new language");
ItemKnowledgeCatalog.Stop();
Console.WriteLine(count+" QoL source and localization checks passed.");Console.WriteLine("Royal map string desk sources (multiplayer / solo): "+desc+" / "+solo);
