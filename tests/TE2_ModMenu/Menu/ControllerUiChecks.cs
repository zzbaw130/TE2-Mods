using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using TE2_ModMenu;
using UnityEngine;

partial class Program
{
    private static void CheckControllerUi()
    {
        foreach(float width in new[]{420f,660f,900f})foreach(int buttons in new[]{1,2,3}){
            var area=new Rect(630,400,width,56);var columns=BindingDialogLayout.Columns(area,buttons);
            Check(columns.Length==buttons&&Math.Abs(columns[0].xMin-area.xMin)<.01f&&Math.Abs(columns[buttons-1].xMax-area.xMax)<.01f,"dialog buttons fill the native combined area");
            for(int i=1;i<buttons;i++)Check(columns[i-1].xMax<columns[i].xMin,"confirm/clear/cancel never overlap");
        }
        var owner=Create("controller-ui");Parse(Schema("{\"section\":\"Settings\",\"key\":\"Switch\",\"type\":\"bool\",\"default\":true},{\"section\":\"Settings\",\"key\":\"Number\",\"type\":\"int\",\"default\":12,\"min\":6,\"max\":18,\"step\":6}")).Bind(owner);
        var toggle=new ModSetting(owner,Entry(owner,"Switch"),()=>false);toggle.AdjustWithController(-1);Check((bool)toggle.Pending==false&&(bool)toggle.Entry.BoxedValue,"controller left stages a switch without applying it");toggle.AdjustWithController(-1);Check((bool)toggle.Pending==false,"holding left keeps a switch off");toggle.AdjustWithController(1);Check((bool)toggle.Pending,"controller right stages the switch back");toggle.AdjustWithController(1);Check((bool)toggle.Pending,"holding right keeps a switch on");
        var number=new ModSetting(owner,Entry(owner,"Number"),()=>false);number.AdjustWithController(1);Check(number.Text=="18"&&(int)number.Entry.BoxedValue==12,"controller right respects numeric step and only updates the draft");number.AdjustWithController(1);Check(number.Text=="18","controller adjustment obeys the maximum");number.AdjustWithController(-1);Check(number.Text=="12","controller left updates the numeric text consistently");
        using(var built=AssemblyDefinition.ReadAssembly(typeof(MenuApi).Assembly.Location))using(var game=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"))){
            TypeDefinition Type(string name)=>built.MainModule.Types.Single(t=>t.Name==name);
            bool Calls(string type,string method,string called)=>Type(type).Methods.Single(m=>m.Name==method).Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.Name==called);
            foreach(string phase in new[]{"Edit","BeginCapture","Conflict"})Check(Calls("ControllerBindingEditor",phase,"Configure"),"controller dialog phase uses literal text and independent button layout: "+phase);
            Check(Calls("ControllerBindingEditor","Close","Release")&&!Calls("ControllerBindingEditor","Close","Hide"),"dialog callback uses the tested single-release path instead of hiding the popup twice");
            Check(Calls("ControllerBindingEditor","CheckConnected","GetButtonUp")&&Calls("ControllerBindingEditor","Close","SuppressCancel"),"B cancels the choice popup without propagating into the parent settings page");
            var edit=Type("ControllerBindingEditor").Methods.Single(m=>m.Name=="Edit");Check(!edit.Body.Instructions.Any(i=>i.OpCode==Mono.Cecil.Cil.OpCodes.Ldstr&&(string)i.Operand=="取消"),"controller choice popup has no visible Return/Cancel button");
            Check(Calls("BindingEditor","BeforeUi","TakeReturnFocus"),"native UI processing restores the initiating row after the popup closes");
            Check(Calls("ControllerBindingEditor","PrepareUi","SetSelectedGameObject")&&Calls("BindingEditor","BeforeUi","PrepareUi"),"queued popup selects Rebind before the next controller submit rather than defaulting to Clear");
            Check(Calls("BindingDialogView","Set","SetNonLocalizedText"),"dialog labels are literal text rather than missing translation tags");
            Check(Calls("BindingDialogView","OnDisable","Restore"),"pooled dialogs restore native label styles, rectangles and navigation on close");
            var row=Type("ModMenuPage").NestedTypes.Single(t=>t.Name=="EditorRow");Check(row.Methods.Single(m=>m.Name=="get_First").Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="_focus"),"each setting navigates through its row proxy rather than directly entering a text field");
            Check(Calls("ModMenuPage","CreateGroup","Configure")&&Calls("ModMenuPage","PrepareController","Handoff"),"group headers expose a highlight and preserve device handoff");
            Check(Calls("BindingEditor","BeforeUi","Handoff")&&Calls("BindingEditor","Populate","FindFocus"),"binding handoff restores the action before normal UI input processing");
            var native=game.MainModule.Types.Single(t=>t.Name=="T17RewiredStandaloneInputModule");
            Check(new[]{"m_LastMouseHoveredObject","m_LastControllerSelected"}.All(n=>native.Fields.Any(f=>f.Name==n))&&native.Methods.Any(m=>m.Name=="UpdateActiveConfig"),"native handoff reflection fields and update method exist");
            var dialog=game.MainModule.Types.Single(t=>t.Name=="T17DialogBox");Check(dialog.Methods.Any(m=>m.Name=="SetButtonText")&&dialog.Fields.Any(f=>f.Name=="m_CancelButton"),"dialog adapter matches the native pooled three-button contract");
        }
    }
}
