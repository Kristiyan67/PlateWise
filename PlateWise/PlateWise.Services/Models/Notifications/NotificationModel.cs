using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Services.Models.Notifications
{
    public class NotificationModel
    {
        public string RecipientId { get; set; } = string.Empty;

        public int RecipeId { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
