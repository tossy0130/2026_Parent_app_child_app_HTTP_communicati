using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _26_01_ParentWpf
{

    // 子→親：一覧レスポンス（パターンA）
    public sealed class PresetListResponseDto
    {
        public string SentAt { get; set; }
        public List<PresetNameDto> Presets { get; set; }
    }

    public sealed class PresetNameDto
    {
        public string PresetName { get; set; }
    }


    // 親→子：検査開始
    public sealed class InspectStartRequestDto
    {
        public string RequestTime { get; set; }      // 親が作り、子はそのまま返す
        public List<string> PresetNames { get; set; } // 選択したプリセット名
        public ImageDto Image { get; set; }          // Base64画像
    }

    public sealed class ImageDto
    {
        public string Format { get; set; } // "png" / "jpg"
        public string Base64 { get; set; }
    }

    // 子→親：検査開始レスポンス
    public sealed class InspectStartResponseDto
    {
        public string RequestTime { get; set; }  // 親が送った値
        public string Status { get; set; }       // "OK" / "Error"（通信エラー扱い）
        public List<string> PresetNames { get; set; }
        public string Error { get; set; }        // Status="Error" のときだけ

        public List<RegionDto> Regions { get; set; }
    }


    public sealed class RegionDto
    {
        public string PresetName { get; set; } // どのプリセットの結果か
        public int X { get; set; }             // 左上X
        public int Y { get; set; }             // 左上Y
        public int W { get; set; }             // 幅
        public int H { get; set; }             // 高さ
    }


}
