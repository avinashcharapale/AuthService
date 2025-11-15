using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Data.Models
{
    public class OtpLoginRequest
    {
        public string EmailOrPhone { get; set; }
        public string Code { get; set; }
    }
}
