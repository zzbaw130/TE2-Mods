using System;
using System.Globalization;
using BepInEx.Configuration;
using TE2_ModMenu;

namespace TE2_Qol
{
    internal static class QolConfigMigration
    {
        internal static void BeforeBind(ConfigFile file)
        {
            // One plan owns the cfg version, including the original layout cleanup.
            ConfigMigrations.Apply(file,new ConfigMigrationPlan(2)
                .Step(1,context=>
                {
                    context.Remove("容量","制作页显示行数");
                    context.Remove("调试","界面间距");
                    context.Remove("调试","格子最大边长");
                })
                .Step(2,context=>
                {
                    context.Transform("工作台","已搜索工作台标记","工作台","标记强度",
                        legacy=>bool.Parse(legacy.Trim())?"75":"0");
                    string raw;int strength;
                    if(context.TryGet("工作台","标记强度",out raw)
                        &&(!int.TryParse(raw,NumberStyles.Integer,CultureInfo.InvariantCulture,out strength)
                            ||strength<0||strength>100||strength%5!=0))
                        throw new FormatException("Desk mark strength must be 0–100 in steps of 5.");
                }));
        }
    }
}
