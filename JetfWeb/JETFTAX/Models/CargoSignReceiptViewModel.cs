using System;
using System.Collections.Generic;
using System.Linq;

namespace JETFTAX.Models
{
    public class CargoSignReceiptViewModel
    {
        public List<UrlItem> UrlList { get; set; }
    }

    public class UrlItem
    {
        public string Url { get; set; }
    }

}