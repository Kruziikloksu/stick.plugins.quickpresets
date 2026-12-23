using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using QuickPresets;
using UnityEngine.UI;
namespace TMPro { public class TextMeshProUGUI:UnityEngine.Obj { public string text; } }
namespace LevelEditor {public enum MapType { Landfall, CustomOnline, CustomLocal }}
namespace UnityEngine {
 public class Obj {
 public static implicit operator bool(Obj x){return x!=null;}
 public string name; public Obj transform { get {return this;} }
 public Obj root {get{return this;}} public Obj parent;
 public Obj Find(string s){return null;}
 public T GetComponent<T>() where T:new(){return new T();}
 public T GetComponentInChildren<T>(bool b) where T:new(){return new T();}
 public T[] GetComponentsInChildren<T>(bool b){return typeof(T)==typeof(OptionsButton) ? new[]{(T)(object)OptionsButton.Instance}:new T[0];}
 }
 public static class JsonUtility {public static string ToJson(object a){return "ok";}}
 public static class Random {public static float Range(float a,float b){return (a+b)/2;}}
 public static class PlayerPrefs {public static string key; public static int rate; public static void SetInt(string k,int v){if(k!="weaponSpawns")throw new Exception();rate=v;} public static void SetString(string k,string s){key=k;} public static void Save(){}}
}
class OptionsHolder {
 public static int weaponsSpawn=1, sent;
 private static void SendOptionsOverNetwork(){sent++;}
}
class OptionsButton:UnityEngine.Obj {
 public static OptionsButton Instance=new OptionsButton{parent=new UnityEngine.Obj{name="weaponSpawns"}};
 public string[] values={"NORMAL","HIGH","NONE","LOW"};
 private int currentIndex=0;
 private TMPro.TextMeshProUGUI text=new TMPro.TextMeshProUGUI();
 public bool Matches(int index){return currentIndex==index && text.text==values[index];}
}
namespace UnityEngine.UI { public class Toggle:UnityEngine.Obj {public bool isOn; private void Set(bool v,bool notify){if(notify)throw new Exception();isOn=v;}}}
class WeaponCategoryTAG:UnityEngine.Obj{}
enum MapWorldsEnum { Woods,CustomLocal,CustomOnline }
class MatchmakingHandler {public static bool IsNetworkMatch;}
class MultiplayerManager {public static bool IsAllowedToChangeOptions=false;}
class GameManager:UnityEngine.Obj {
 public static bool inFight=true;
 private float extraSpawnWeaponTime=1f, randomWeaponCounter=11f;
 public float Left {get{return randomWeaponCounter;}}
 public static GameManager Instance=new GameManager();
 private WeaponSelectionHandler m_WeaponSelectionHandler=new WeaponSelectionHandler();
 public WeaponSelectionHandler Handler {get{return m_WeaponSelectionHandler;}}
}
class LevelSelection { public int[] GetLevelsWithWorld(MapWorldsEnum t){return new[]{1,2};}}
class SingleMapUI {public LevelEditor.MapType MapTypeEnum;public string MapIndex; public bool IsLocallyActive; public Toggle MapToggle=new Toggle();}
class MapSelectionHandler:UnityEngine.Obj {
 public static MapSelectionHandler Instance=new MapSelectionHandler();
 public class MapCategoryUI {public string CategoryName;public bool IsActive; public Toggle CategoryToggle=new Toggle(); public List<SingleMapUI> CategoryMaps=new List<SingleMapUI>();}
 public class SavedMaps {public bool RandomOrderedMaps; public Slot[] SaveableCategories=new[]{new Slot{CategoryName="Woods"},new Slot{CategoryName="CustomOnline"}};}
 public class Slot {public string CategoryName;public bool CategoryActive; public string[] Indexes=new[]{"2","1"}; public bool[] Actives=new bool[2];}
 private List<MapCategoryUI> m_Categories=new List<MapCategoryUI>();
 private SavedMaps m_Saved=new SavedMaps();
 private Toggle m_RandomOrderMapsToggle=new Toggle();
 private bool m_RandomOrderMaps=true;
 private void UpdateCategoryColor(Toggle t){}
 public void Test(){
 var cat=new MapCategoryUI{CategoryName="Woods",IsActive=true};
 var online=new MapCategoryUI{CategoryName="CustomOnline",IsActive=true};
 var local=new MapCategoryUI{CategoryName="CustomLocal",IsActive=true};
 m_Categories.AddRange(new[]{cat,online,local});
 cat.CategoryMaps.Add(new SingleMapUI{MapIndex="1",IsLocallyActive=true});
 cat.CategoryMaps.Add(new SingleMapUI{MapIndex="2"});
 cat.CategoryMaps.Add(new SingleMapUI{MapIndex="127",IsLocallyActive=true});
 online.CategoryMaps.Add(new SingleMapUI{MapIndex="1",MapTypeEnum=LevelEditor.MapType.CustomOnline});
 var p=GameSettings.Capture(true,"地图");
 cat.IsActive=false;cat.CategoryMaps[0].IsLocallyActive=false;cat.CategoryMaps[1].IsLocallyActive=true;
 m_RandomOrderMaps=false;online.IsActive=false;
 GameSettings.Apply(Preset.Decode(p.Encode(),true));
 Assert.That(p.Matches(GameSettings.Capture(true,"改名")));
 m_RandomOrderMaps=false;
 Assert.That(!p.Matches(GameSettings.Capture(true,"地图")));
 m_RandomOrderMaps=true;
 cat.CategoryMaps[0].IsLocallyActive=false;
 Assert.That(!p.Matches(GameSettings.Capture(true,"地图")));
 cat.CategoryMaps[0].IsLocallyActive=true;
 cat.IsActive=false;
 Assert.That(!p.Matches(GameSettings.Capture(true,"地图")));
 cat.IsActive=true;
 Assert.That(cat.IsActive && cat.CategoryMaps[0].MapToggle.isOn && !cat.CategoryMaps[1].IsLocallyActive && !online.IsActive && local.IsActive && !online.CategoryMaps[0].IsLocallyActive && !p.On(127) && cat.CategoryMaps[2].IsLocallyActive && m_RandomOrderMaps && m_RandomOrderMapsToggle.isOn && m_Saved.SaveableCategories[0].Actives[1] && !m_Saved.SaveableCategories[1].Actives[1] && UnityEngine.PlayerPrefs.key=="SavedMaps");
 }
}
class WeaponSelectionHandler:UnityEngine.Obj {
 public class SingleWeaponUI {public bool IsLocallyActive;public string Category,WeaponName;public byte WeaponIndex,Rarity;}
 public class WeaponCategoryUI {public string Category;public byte Index;public bool IsActive;}
 public class SavedWeapons {public bool[] Actives=new bool[72];}
 private List<WeaponCategoryUI> m_Categories=new List<WeaponCategoryUI>();
 private List<SingleWeaponUI> m_Weapons=new List<SingleWeaponUI>();
 private List<byte> m_WeaponRaritiesArray=new List<byte>{6,6,6,59,59};
 private SavedWeapons m_Saved=new SavedWeapons();
 private int m_NumberOfWeapons=65;
 public void Test(){
 var a=new WeaponCategoryUI{Category="Pistols",IsActive=true};
 var b=new WeaponCategoryUI{Category="Extra",Index=255,IsActive=true};
 m_Categories.AddRange(new[]{b,null,a});
 var x=new SingleWeaponUI{WeaponIndex=0,Category="Pistols",Rarity=3,IsLocallyActive=true};
 var y=new SingleWeaponUI{WeaponIndex=6,Category="Pistols",Rarity=2};
 var z=new SingleWeaponUI{WeaponIndex=59,Category="Extra",Rarity=10,IsLocallyActive=true};
 m_Weapons.AddRange(new[]{z,y,null,x});
 var p=GameSettings.Capture(false,"掉落");
 var maps=GameSettings.Capture(true,"地图");
 z.IsLocallyActive=false;
 Assert.That(p.Matches(GameSettings.Capture(false,"同设置")));
 z.IsLocallyActive=true;
 x.IsLocallyActive=false;
 Assert.That(!p.Matches(GameSettings.Capture(false,"掉落")));
 x.IsLocallyActive=true;
 Assert.That(p.SpawnRate==1 && OptionsHolder.sent==0);
 OptionsHolder.weaponsSpawn=3;
 Assert.That(!p.Matches(GameSettings.Capture(false,"掉落")) && maps.Matches(GameSettings.Capture(true,"地图")));
 x.IsLocallyActive=false;y.IsLocallyActive=true;a.IsActive=false;m_Saved.Actives[59]=true;
 MatchmakingHandler.IsNetworkMatch=true;
 Assert.Reject(()=>GameSettings.Apply(p));
 Assert.That(!a.IsActive && !x.IsLocallyActive);
 MatchmakingHandler.IsNetworkMatch=false;
 GameSettings.Apply(Preset.Decode(p.Encode(),false));
 Assert.That(p.Matches(GameSettings.Capture(false,"掉落")));
 Assert.That(OptionsHolder.weaponsSpawn==1 && OptionsButton.Instance.Matches(1) && UnityEngine.PlayerPrefs.rate==1 && GameManager.Instance.Left==5f);
 MatchmakingHandler.IsNetworkMatch=true; MultiplayerManager.IsAllowedToChangeOptions=true;
 p.SpawnRate=2; GameSettings.Apply(p);
 Assert.That(OptionsHolder.sent==1 && OptionsButton.Instance.Matches(2) && OptionsHolder.weaponsSpawn==2);
 p.SpawnRate=1; GameSettings.Apply(p); GameSettings.Apply(p);
 Assert.That(OptionsHolder.sent==2 && GameManager.Instance.Left==1.75f);
 MatchmakingHandler.IsNetworkMatch=false;
 Assert.That(x.IsLocallyActive && !y.IsLocallyActive && z.IsLocallyActive && !p.On(59) && b.IsActive && m_Saved.Actives[59] && m_Saved.Actives[0] && m_Saved.Actives[65] && m_WeaponRaritiesArray.SequenceEqual(new byte[]{59,59,0,0,0}) && UnityEngine.PlayerPrefs.key=="SavedWeapons");
 p.Set(256,false);GameSettings.Apply(p);
 Assert.That(m_WeaponRaritiesArray.SequenceEqual(new byte[]{59,59}) && x.IsLocallyActive);
 }
}
class Assert {
 public static int count;
 public static void That(bool ok){if(!ok)throw new Exception("failed "+count);count++;}
 public static void Reject(Action action){try{action();}catch{count++;return;}throw new Exception("not rejected");}
 static void Main(){
 var root=Path.Combine(Path.GetTempPath(),"TestPresets-"+Guid.NewGuid().ToString("N"));
 var m=new Library(root,true);var d=new Library(root,false);
 m.Load(Console.WriteLine);d.Load(Console.WriteLine);
 var p=new Preset(true,"测试🦊"){RandomOrder=true};
 var q=new Preset(false,p.Name);
 for(int i=0;i<288;i++)p.Set(i,i%3==0);
 var s=p.Encode();var r=Preset.Decode(s,true);
 That(r.Name==p.Name && r.RandomOrder && r.Bits.SequenceEqual(p.Bits));
 Reject(()=>Preset.Decode(s,false));Reject(()=>Preset.Decode(s.Replace("-M2","-D2"),false));
 Reject(()=>Preset.Decode(s.Replace("-M2","-M1"),true));
 for(int i=0;i<4;i++){q.SpawnRate=i;That(Preset.Decode(q.Encode(),false).SpawnRate==i);}
 q.SpawnRate=4;Reject(()=>q.Encode());q.SpawnRate=3;
 Reject(()=>Preset.Decode(s.Substring(0,s.Length-6),true));
 Reject(()=>Preset.Decode(s.Substring(0,10)+"!"+s.Substring(11),true));
 Reject(()=>Preset.Decode(s.Substring(0,12)+(s[12]=='A'?"B":"A")+s.Substring(13),true));
 m.Save(p);d.Save(q);
 Reject(()=>m.Save(r));Reject(()=>m.Save(q));Reject(()=>new Preset(false,"   "));
 r.Name="新名称";m.Save(r,p);m.Load(Console.WriteLine);d.Load(Console.WriteLine);
 That(m.Items[0].FilePath==p.FilePath && m.Items[0].Matches(p) && !p.Matches(q));
 That(m.Items[0].Name=="新名称" && d.Items[0].Name==q.Name && d.Items[0].SpawnRate==3 && m.Items[0].RandomOrder);
 m.Delete(m.Items[0]);d.Delete(d.Items[0]);
 Directory.Delete(Path.Combine(root,"Maps"));Directory.Delete(Path.Combine(root,"Drops"));Directory.Delete(root);
 MapSelectionHandler.Instance.Test();GameManager.Instance.Handler.Test();
 Console.WriteLine("PASS "+count+" checks; example length "+s.Length);
 }
}
