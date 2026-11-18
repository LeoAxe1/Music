using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TL;
namespace musico
{
    public class AudioTrack
    {
        public string Title { get; set; } = "Без названия";
        public string Performer { get; set; } = "Неизвестный исполнитель";
        public string DurationFormatted { get; set; } = "00:00";
        public Document? TelegramDocument { get; set; }
        public string? LocalFilePath { get; set; }
    }
}
