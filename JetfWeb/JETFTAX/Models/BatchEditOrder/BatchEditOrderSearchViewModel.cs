using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace JETFTAX.Models.BatchEditOrder
{
    public class BatchEditOrderSearchViewModel
    {
        [Display(Name = "資料來源")]
        public string source { get; set; }

        [Display(Name = "資料來源")]
        public IEnumerable<SelectListItem> ddlSourceList { get; set; }
    }
}