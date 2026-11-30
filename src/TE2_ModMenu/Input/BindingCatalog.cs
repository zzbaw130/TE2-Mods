using System.Collections.Generic;
using Rewired;
namespace TE2_ModMenu
{
    internal static class BindingCatalog
    {
        internal const string CloseBindingId="游戏/native/UI_Close";
        internal static InputAction CloseAction()
        {foreach(var action in ReInput.mapping.Actions)if(action.name=="UI_Close")return action;return null;}
        internal static ControllerMap CloseSource(IList<ControllerMap> maps)
        {
            ControllerMap fallback=null;
            foreach(var map in maps){if(!map.enabled||map.controllerType!=ControllerType.Keyboard)continue;var category=ReInput.mapping.GetMapCategory(map.categoryId);if(category==null)continue;
                if(category.name=="UI")return map;if(category.name=="Default"&&fallback==null)fallback=map;
            }return fallback;
        }
        internal static bool CommonCloseContext(string context)
        {return context=="游戏"||BindingPolicy.Self(context)||context==BindingPolicy.InteractionContext;}
        internal static void ImportClose(IList<ControllerMap> maps)
        {
            if(BindingStore.Known(CloseBindingId))return;var action=CloseAction();if(action==null)return;
            string selected=null;int rank=int.MaxValue;
            foreach(var map in maps){if(map.controllerType!=ControllerType.Keyboard&&map.controllerType!=ControllerType.Mouse)continue;
                var category=ReInput.mapping.GetMapCategory(map.categoryId);if(category==null)continue;var slots=new Dictionary<Pole,int>();
                foreach(var element in map.GetElementMaps())if(element.actionId==action.id){int slot;slots.TryGetValue(element.axisContribution,out slot);slots[element.axisContribution]=slot+1;
                    if(BindingGroups.Locked(action.name,BindingRuntime.From(element,map.controllerType)))continue;
                    string id=BindingStore.Id("游戏",map,action.id,element.axisContribution,slot);if(!BindingStore.Known(id))continue;string raw=BindingStore.Raw(id);
                    int priority=BindingGroups.SourceRank(category.name);if(raw!="inherit"&&raw!="native"&&priority<rank){selected=raw;rank=priority;}
                }
            }
            BindingStore.Set(CloseBindingId,selected??"native");BindingStore.Save();
        }
        // A native action without a desktop button still needs one editable row.
        // Use a single keyboard map rather than synthesizing it in every map.
        internal static ControllerMap MapKeyboard(IList<ControllerMap> maps)
        {
            ControllerMap fallback=null;
            foreach(var map in maps)
            {var category=ReInput.mapping.GetMapCategory(map.categoryId);if(map.controllerType!=ControllerType.Keyboard||category==null||category.name!="MainMap")continue;if(map.enabled)return map;if(fallback==null)fallback=map;}
            return fallback;
        }
        internal static IEnumerable<InputAction> MissingMapButtons(IList<ControllerMap> maps)
        {
            var buttons=new HashSet<int>();
            foreach(var map in maps)
            {
                if(map.controllerType!=ControllerType.Keyboard&&map.controllerType!=ControllerType.Mouse)continue;
                var category=ReInput.mapping.GetMapCategory(map.categoryId);
                if(category==null||!BindingPolicy.Category("地图",category.name))continue;
                foreach(var element in map.GetElementMaps())if(element.elementType==ControllerElementType.Button)buttons.Add(element.actionId);
            }
            foreach(var action in ReInput.mapping.Actions)if(BindingPolicy.MapButton(action.name)&&!buttons.Contains(action.id))yield return action;
        }
        internal static int Slot(ControllerMap map,int action,Pole pole)
        {int count=0;foreach(var element in map.GetElementMaps())if(element.actionId==action&&element.axisContribution==pole)count++;return count;}
        internal static IEnumerable<ControllerMap> MapSources(IList<ControllerMap> maps,InputAction action)
        {
            var primary=MapKeyboard(maps);if(primary!=null)yield return primary;
            // Earlier releases wrote virtual buttons into several categories.
            // Keep any explicit keys on those aliases in the same logical row.
            foreach(var map in maps)
            {
                if(map==primary||(map.controllerType!=ControllerType.Keyboard&&map.controllerType!=ControllerType.Mouse))continue;
                var category=ReInput.mapping.GetMapCategory(map.categoryId);if(category==null||!BindingPolicy.Category("地图",category.name))continue;
                string raw=BindingStore.Raw(BindingStore.Id("地图",map,action.id,Pole.Positive,Slot(map,action.id,Pole.Positive)));
                if(raw!="inherit"&&raw!="native"&&KeyBinding.Parse(raw).Key!=UnityEngine.KeyCode.None)yield return map;
            }
        }
        internal static bool ShowElement(string context,string action,bool axis)
        {return !(context=="地图"&&axis&&(action=="ZoomIn"||action=="ZoomOut"));}
    }
}
