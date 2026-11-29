using System.Collections.Generic;
using Rewired;
namespace TE2_KeyboardTweak
{
    internal static class BindingCatalog
    {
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
