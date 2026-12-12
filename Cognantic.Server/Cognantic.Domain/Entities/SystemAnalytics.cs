using Cognantic.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cognantic.Domain.Entities;
public class SystemAnalytics : BaseEntity
{
    public int TotalPatients { get; set; }
    public int ActiveTherapists { get; set; }
    public decimal GrossRevenue { get; set; }
    public decimal PlatformNet { get; set; }
}