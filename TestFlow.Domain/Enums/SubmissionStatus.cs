using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFlow.Domain.Enums
{
    public enum SubmissionStatus
    {
        Pending = 1,    // Bekliyor
        Processing = 2, // Docker'da çalışıyor
        Completed = 3,  // Bitti
        Failed = 4      // Hata oluştu
    }
}
