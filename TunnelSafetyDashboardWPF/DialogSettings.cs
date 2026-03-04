using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TunnelSafetyDashboardWPF
{
    public class WorkProgressSettings
    {
        public double TotalLength { get; set; }
        public double WorkedLength { get; set; }
    }

    public class NoticeSettings
    {
        public string NoticeText { get; set; } = "";
    }

    public class IlluminationSettings
    {
        public string Area1 { get; set; } = "";
        public string Area2 { get; set; } = "";
        public string Area3 { get; set; } = "";
    }

    public class WorkContentsSettings
    {
        public List<string> StartItems { get; set; } = [];
        public List<string> EndItems { get; set; } = [];
    }

   
}
