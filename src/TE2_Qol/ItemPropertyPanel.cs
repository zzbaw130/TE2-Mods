using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    internal sealed class ItemPropertyPanel:MonoBehaviour
    {
        private sealed class Token{internal Image Icon;internal Text Fallback,Value;}
        private sealed class StatLine{internal RectTransform Root;internal readonly List<Token> Tokens=new List<Token>();}
        private sealed class Cell{internal RectTransform Root;internal Text Text;internal StatLine Line;}
        private sealed class Table
        {internal RectTransform Root;internal GridLayoutGroup Grid;internal TooltipTableRules Rules;internal Cell[] Cells;}
        private RectTransform _root;
        private T17Text _reference;
        private Table _weapon,_tool;
        private StatLine _consumable;
        private Text _weaponHeading,_toolHeading,_outfit,_consumableHeading;
        private float _unit,_lineHeight,_rule;
        internal float BlankLine{get{return _lineHeight;}}

        private void Style(Text text)
        {
            text.font=_reference.font;text.fontSize=_reference.fontSize;text.fontStyle=_reference.fontStyle;
            text.lineSpacing=_reference.lineSpacing;text.color=_reference.color;text.supportRichText=false;
            text.resizeTextForBestFit=false;text.horizontalOverflow=HorizontalWrapMode.Overflow;
            text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;
        }
        private Text Label(string name,Transform parent)
        {var text=UiFactory.Node(name,parent).AddComponent<Text>();text.alignment=TextAnchor.MiddleCenter;Style(text);return text;}
        private float Measure(string text,bool height)
        {
            var settings=_reference.GetGenerationSettings(Vector2.zero);
            settings.resizeTextForBestFit=false;settings.horizontalOverflow=HorizontalWrapMode.Overflow;settings.verticalOverflow=VerticalWrapMode.Overflow;
            return (height?_reference.cachedTextGeneratorForLayout.GetPreferredHeight(text,settings)
                :_reference.cachedTextGeneratorForLayout.GetPreferredWidth(text,settings))/_reference.pixelsPerUnit;
        }
        private float Paragraph(ref Text text,string name,string value,float width,float top)
        {
            if(text==null)text=Label(name,_root);text.gameObject.SetActive(true);Style(text);text.text=value;
            text.alignment=TextAnchor.UpperLeft;text.horizontalOverflow=HorizontalWrapMode.Wrap;
            float height=text.cachedTextGeneratorForLayout.GetPreferredHeight(value,text.GetGenerationSettings(new Vector2(width,0f)))/text.pixelsPerUnit;
            NativeInventoryPanels.Place(text.rectTransform,_root,new Rect(0,-top-height,width,height));return height;
        }
        private Table CreateTable(string name,int rows,int columns)
        {
            var root=UiFactory.Node(name,_root).transform as RectTransform;
            var table=new Table{Root=root,Grid=root.gameObject.AddComponent<GridLayoutGroup>(),Rules=root.gameObject.AddComponent<TooltipTableRules>(),Cells=new Cell[rows*columns]};
            table.Grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;table.Grid.constraintCount=columns;
            table.Grid.startAxis=GridLayoutGroup.Axis.Horizontal;table.Grid.startCorner=GridLayoutGroup.Corner.UpperLeft;
            table.Grid.spacing=Vector2.zero;table.Grid.padding=new RectOffset();
            for(int i=0;i<table.Cells.Length;i++)
            {
                var cell=UiFactory.Node("Cell_"+i,root).transform as RectTransform;
                table.Cells[i]=new Cell{Root=cell,Text=Label("Value",cell),Line=CreateLine("Stats",cell)};
            }
            return table;
        }
        private StatLine CreateLine(string name,Transform parent)
        {return new StatLine{Root=UiFactory.Node(name,parent).transform as RectTransform};}
        private void Title(Cell cell,string value,float width,float height)
        {
            cell.Line.Root.gameObject.SetActive(false);cell.Text.gameObject.SetActive(true);Style(cell.Text);cell.Text.text=value;
            var rect=cell.Text.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=Vector2.one*.5f;
            float padding=_unit*.125f+_rule;rect.offsetMin=Vector2.one*padding;rect.offsetMax=-rect.offsetMin;
            float preferred=Measure(value,false),available=Mathf.Max(0f,width-padding*2f);
            if(preferred>available&&preferred>0f)cell.Text.fontSize=Mathf.Max(1,Mathf.FloorToInt(_reference.fontSize*available/preferred));
        }
        private float SizeTable(Table table,int rows,int columns,float width,float top)
        {
            float rowHeight=_lineHeight+_unit*.5f,height=rows*rowHeight;
            table.Root.gameObject.SetActive(true);NativeInventoryPanels.Place(table.Root,_root,new Rect(0,-top-height,width,height));
            table.Grid.cellSize=new Vector2(width/columns,rowHeight);
            var tint=_reference.color;tint.a*=.6f;table.Rules.Configure(rows,columns,_rule,tint);
            LayoutRebuilder.ForceRebuildLayoutImmediate(table.Root);return height;
        }
        private void Values(Cell cell,Sprite[] icons,string[] fallbacks,string[] values,float width,float height)
        {
            cell.Text.gameObject.SetActive(false);cell.Line.Root.gameObject.SetActive(true);
            SetLine(cell.Line,icons,fallbacks,values,width-_unit*.25f-_rule*2f,height);
        }
        private void SetLine(StatLine line,Sprite[] icons,string[] fallbacks,string[] values,float width,float height)
        {
            float gap=_unit*.125f,groupGap=_unit*.375f,total=0f;
            var lengths=new float[values.Length];
            for(int i=0;i<values.Length;i++)
            {
                if(i>=line.Tokens.Count)
                {
                    var icon=UiFactory.Node("Icon_"+i,line.Root).AddComponent<Image>();icon.raycastTarget=false;icon.preserveAspect=true;
                    line.Tokens.Add(new Token{Icon=icon,Fallback=Label("IconFallback_"+i,line.Root),Value=Label("Number_"+i,line.Root)});
                }
                var token=line.Tokens[i];token.Icon.sprite=icons[i];token.Icon.gameObject.SetActive(icons[i]!=null);
                token.Fallback.gameObject.SetActive(icons[i]==null);Style(token.Fallback);token.Fallback.text=fallbacks[i];
                token.Value.gameObject.SetActive(true);Style(token.Value);token.Value.text=values[i];
                lengths[i]=Measure(values[i],false);total+=_unit+gap+lengths[i]+(i>0?groupGap:0f);
            }
            for(int i=values.Length;i<line.Tokens.Count;i++)
            {line.Tokens[i].Icon.gameObject.SetActive(false);line.Tokens[i].Fallback.gameObject.SetActive(false);line.Tokens[i].Value.gameObject.SetActive(false);}
            var rect=line.Root;rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.pivot=Vector2.one*.5f;
            rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(total,_lineHeight);rect.localScale=Vector3.one;
            float x=-total*.5f;
            for(int i=0;i<values.Length;i++)
            {
                var token=line.Tokens[i];var iconRect=new Rect(x,-_unit*.5f,_unit,_unit);
                NativeInventoryPanels.Place(token.Fallback.rectTransform,rect,iconRect);
                var sprite=icons[i];
                if(sprite!=null&&(sprite.name=="Hud_MenuIcon_Crafting"||sprite.name=="CRFT_SturdyPickaxe_001"))
                {
                    // 只补偿这两枚精灵的视觉留白：放大20%，下移十分之一个字高。
                    // 保留原排版占位，避免改变闪电及数值的尺寸和间距。
                    float extra=_unit*.2f;
                    iconRect=new Rect(x-extra*.5f,-(_unit+extra)*.5f-_unit*.1f,_unit+extra,_unit+extra);
                }
                NativeInventoryPanels.Place(token.Icon.rectTransform,rect,iconRect);
                NativeInventoryPanels.Place(token.Value.rectTransform,rect,new Rect(x+_unit+gap,-_lineHeight*.5f,lengths[i],_lineHeight));
                x+=_unit+gap+lengths[i]+groupGap;
            }
            float scale=Mathf.Min(1f,Mathf.Min(Mathf.Max(0f,width)/Mathf.Max(total,_rule),height/Mathf.Max(_lineHeight,_rule)));
            rect.localScale=new Vector3(scale,scale,1f);
        }
        internal float Bind(ItemData item,T17Text reference,float width)
        {
            _reference=reference;if(_root==null)_root=transform as RectTransform;
            // 先固定父容器左上锚点，再创建子布局；后续高度变化不会移动表格原点。
            _root.anchorMin=_root.anchorMax=Vector2.up;_root.pivot=Vector2.up;
            _root.anchoredPosition=Vector2.zero;_root.sizeDelta=new Vector2(width,0f);
            _unit=Measure("田",false);if(_unit<=0f)_unit=reference.fontSize;
            _lineHeight=Measure("田",true);if(_lineHeight<=0f)_lineHeight=_unit;
            _rule=_unit/Mathf.Max(1,reference.fontSize);
            var data=ItemSpecificDetails.Read(item,item!=null&&item.IsOutfit()?ItemKnowledgeCatalog.OutfitUses(item.m_ItemDataID):null);float top=0f;
            if(_weapon!=null)_weapon.Root.gameObject.SetActive(false);
            if(_tool!=null)_tool.Root.gameObject.SetActive(false);
            if(_consumable!=null)_consumable.Root.gameObject.SetActive(false);
            if(_weaponHeading!=null)_weaponHeading.gameObject.SetActive(false);
            if(_toolHeading!=null)_toolHeading.gameObject.SetActive(false);
            if(_outfit!=null)_outfit.gameObject.SetActive(false);
            if(_consumableHeading!=null)_consumableHeading.gameObject.SetActive(false);
            if(data.Weapon!=null)
            {
                top+=Paragraph(ref _weaponHeading,"WeaponHeading",QolText.N("Text.ItemTooltip.Weapon")+QolText.Colon,width,top)+_unit*.125f;
                if(_weapon==null)_weapon=CreateTable("Weapon_2x3",2,3);
                float height=SizeTable(_weapon,2,3,width,top),cellWidth=width/3f,rowHeight=height/2f;
                var values=new[]{QolText.N("Text.Stats.WeaponDamage"),QolText.T("Details.AttackSpeed"),QolText.N("Text.Stats.WeaponRange"),data.Weapon.Damage,ItemSpecificDetails.Number(data.Weapon.Recovery)+"s",ItemSpecificDetails.Number(data.Weapon.Range)};
                for(int i=0;i<values.Length;i++)Title(_weapon.Cells[i],values[i],cellWidth,rowHeight);
                top+=height;
            }
            if(data.Tools!=null)
            {
                if(top>0f)top+=_lineHeight;
                top+=Paragraph(ref _toolHeading,"ToolHeading",QolText.N("Text.ItemTooltip.Tool")+QolText.Colon,width,top)+_unit*.125f;
                if(_tool==null)_tool=CreateTable("Tool_4x2",4,2);
                float height=SizeTable(_tool,4,2,width,top),cellWidth=width/2f,rowHeight=height/4f;
                var icons=NativeItemStatIcons.Read();var headings=new[]{QolText.N("HUD.Tutorial.UndergroundDigHeader"),QolText.T("Details.Chipping"),QolText.N("Text.Emote.Cut"),QolText.N("Text.Editor.VentCover.Name")};
                for(int i=0;i<data.Tools.Length;i++)
                {
                    int header=(i/2)*4+i%2,value=header+2;var tool=data.Tools[i];
                    Title(_tool.Cells[header],headings[i],cellWidth,rowHeight);
                    if(!tool.Supported)Title(_tool.Cells[value],QolText.N("Text.EquipmentStat.OutfitType.None"),cellWidth,rowHeight);
                    // 顺序固定为耐久消耗、体力消耗、破坏比例，图标和数值逐项对应。
                    else Values(_tool.Cells[value],new[]{icons.Durability,icons.Energy,icons.Damage},new[]{QolText.T("Details.DurabilityShort"),QolText.N("Text.Stats.Stamina"),QolText.N("Text.Stats.WeaponDamage")},
                        new[]{ItemSpecificDetails.Number(tool.Durability),ItemSpecificDetails.Number(tool.Energy),ItemSpecificDetails.Number(tool.Damage)+"%"},cellWidth,rowHeight);
                }
                top+=height;
            }
            if(data.Outfit!=null)
            {
                if(top>0f)top+=_lineHeight;
                top+=Paragraph(ref _outfit,"OutfitEffects",QolText.N("Text.ItemTooltip.Outfit")+QolText.Colon+data.Outfit,width,top);
            }
            if(data.Consumable)
            {
                if(top>0f)top+=_lineHeight;
                string title=QolText.N("Text.ItemTooltip.Consumable")+QolText.Colon;float titleWidth=Measure(title,false);
                Paragraph(ref _consumableHeading,"ConsumableHeading",title,titleWidth,top);
                _consumableHeading.horizontalOverflow=HorizontalWrapMode.Overflow;
                if(_consumable==null)_consumable=CreateLine("Consumable",_root);
                _consumable.Root.gameObject.SetActive(true);var icons=NativeItemStatIcons.Read();
                float gap=_unit*.125f,available=Mathf.Max(0f,width-titleWidth-gap);
                SetLine(_consumable,new[]{icons.Health,icons.Energy},new[]{QolText.N("Text.Stats.Health"),QolText.N("Text.Stats.Stamina")},new[]{ItemSpecificDetails.Signed(data.Health),ItemSpecificDetails.Signed(data.Energy)},available,_lineHeight);
                _consumable.Root.anchorMin=_consumable.Root.anchorMax=Vector2.up;
                float used=_consumable.Root.sizeDelta.x*_consumable.Root.localScale.x;
                _consumable.Root.anchoredPosition=new Vector2(titleWidth+gap+used*.5f,-top-_lineHeight*.5f);top+=_lineHeight;
            }
            _root.sizeDelta=new Vector2(width,top);_root.gameObject.SetActive(top>0f);return top;
        }
    }
}
