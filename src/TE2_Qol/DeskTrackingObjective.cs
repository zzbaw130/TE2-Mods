using System.Collections.Generic;
namespace TE2_Qol
{
    // 一棵本局收集任务树管理多个物品目标，不接入随机任务或奖励生成。
    internal sealed class DeskTrackingObjective:QuestIntroObjective
    {
        private readonly ItemCollectionProgress _progress;
        private ObjectiveSubGoalHUD[] _rows;
        private readonly List<string> _lines=new List<string>();
        private readonly List<string> _details=new List<string>();
        private string[] _shown;
        private bool[] _bound;
        private int _required=-1,_collected=-1;
        private string _language;
        internal DeskTrackingObjective(ItemCollectionProgress progress)
        {
            _progress=progress;Reward=(RewardType)0;MoneyReward=0;
            m_ReputationGainOnSuccess=0;m_ReputationLossOnCancel=0;m_ReputationLossOnFailed=0;
            m_bIsLogable=true;m_bUsePerObjectiveTitles=false;m_bShouldShowQuestArrow=false;
        }
        internal string Title {get{return m_QLocalizedObjectiveName;}}
        internal string Description {get{return m_QLocalizedDescription;}}
        internal string Summary {get{return m_LocalizedDescription;}}
        internal bool Refresh(IList<string> lines,IList<string> details)
        {
            if(_language==QolText.Language&&_required==_progress.TotalRequired&&_collected==_progress.TotalCollected
                &&TrackingPresentation.Same(_lines,lines)&&TrackingPresentation.Same(_details,details))return false;
            _language=QolText.Language;_required=_progress.TotalRequired;_collected=_progress.TotalCollected;
            _lines.Clear();for(int i=0;i<lines.Count;i++)_lines.Add(lines[i]);
            _details.Clear();for(int i=0;i<details.Count;i++)_details.Add(details[i]);
            m_QLocalizedObjectiveName=QolText.F("Tracking.Title",QolText.N("Text.Gifting.Item"),_progress.TotalCollected,_progress.TotalRequired);
            m_LocalizedObjectiveName=m_QLocalizedObjectiveName;
            m_LocalizedDescription=QolText.F("Tracking.Summary",_progress.TotalCollected,_progress.TotalRequired,lines.Count);
            var descriptions=new string[details.Count];for(int i=0;i<details.Count;i++)descriptions[i]=details[i];
            m_QLocalizedDescription=string.Join("\n",descriptions);DrawRows();return true;
        }
        public override int SetHUDInfo(ref ObjectiveSubGoalHUD[] infoList)
        {_rows=infoList;_shown=infoList!=null?new string[infoList.Length]:null;_bound=infoList!=null?new bool[infoList.Length]:null;return DrawRows();}
        private int DrawRows()
        {
            if(_rows==null)return 0;
            int used=System.Math.Min(_rows.Length,_lines.Count);
            for(int i=0;i<_rows.Length;i++)
            {
                var row=_rows[i];if(row==null)continue;
                if(i>=used){if(row.gameObject.activeSelf)row.Hide();_bound[i]=false;_shown[i]=null;continue;}
                if(!_bound[i]||!row.gameObject.activeSelf)
                {row.Show(PlayerOwner);row.SetObjective(this);_bound[i]=true;_shown[i]=null;}
                if(row.m_Info!=null)
                {
                    string value=i==used-1&&_lines.Count>used?QolText.F("Tracking.More",_lines.Count-i,QolText.N("Text.Menu.JournalTitle"),QolText.N("Text.Gifting.Item")):_lines[i];
                    if(_shown[i]!=value)
                    {row.m_Info.m_bNeedsLocalization=false;row.m_Info.text=value;_shown[i]=value;}
                }
            }
            return used;
        }
        public override void ClearHUDInfo(){_rows=null;_shown=null;_bound=null;}
        protected override void Child_PreAction(){}
        protected override bool Child_EvaluateStatus(){return _progress.Complete;}
        protected override bool Child_EvaluateDependencies(){return _progress.Complete;}
        // 地图标记独立于 HUD 焦点；查看原生任务时仍可继续收集。
        protected override void Child_SetHUDPins(bool on){}
        protected override void Child_SetHUDArrow(bool on){}
        protected override void Child_PostAction(){}
        protected override void Child_Reset(){}
    }
}
