using SiraUtil.Zenject;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Zenject;

namespace HttpStatusExtention.PPCounters
{
    public class AccSaberData : IAsyncInitializable
    {
        public bool DataInit { get; private set; } = false;
        [Inject]
        private readonly PPDownloader _ppDownloader;
        private readonly Dictionary<SongID, float> _rankedMaps = new Dictionary<SongID, float>();

        public async Task InitializeAsync(CancellationToken token)
        {
            try {
                if (await this._ppDownloader.WaitForInitializationAsync(token)) {
                    this.CreateRankedMapsDict(this._ppDownloader.AccSaberData);
                }
            }
            finally {
                this.DataInit = true;
            }
        }

        public float GetComplexity(SongID songID)
        {
            return !this.DataInit ? 0 : !this._rankedMaps.ContainsKey(songID) ? 0 : this._rankedMaps[songID];
        }

        public bool IsRanked(SongID songID)
        {
            return this._rankedMaps.ContainsKey(songID);
        }

        private void CreateRankedMapsDict(List<AccSaberRankedMap> rankedMaps)
        {
            if (rankedMaps == null) {
                Plugin.Log.Warn("AccSaber ranked maps are not available.");
                return;
            }
            foreach (var rankedMap in rankedMaps) {
                if (string.IsNullOrEmpty(rankedMap.songHash) || string.IsNullOrEmpty(rankedMap.difficulty)) {
                    continue;
                }
                // SongID は譜面特性を持たないため Standard 以外は除外する (省略時は Standard)。
                if (!string.IsNullOrEmpty(rankedMap.characteristic)
                    && !string.Equals(rankedMap.characteristic, "Standard", StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }
                if (!TryParseDifficulty(rankedMap.difficulty, out var beatmapDifficulty)) {
                    // 不明な難易度は無視する。
                    continue;
                }
                var id = rankedMap.songHash.ToUpper();
                var songID = new SongID(id, beatmapDifficulty);
                this._rankedMaps[songID] = rankedMap.complexity;
            }
        }

        /// <summary>
        /// AccSaber Reloaded API の難易度 ("EXPERT_PLUS" 等の列挙名、または 1/3/5/7/9 の数値) を変換する。
        /// </summary>
        private static bool TryParseDifficulty(string difficulty, out BeatmapDifficulty result)
        {
            result = BeatmapDifficulty.Easy;
            switch (difficulty.Replace("_", "").ToLower()) {
                case "easy":
                case "1":
                    result = BeatmapDifficulty.Easy;
                    return true;
                case "normal":
                case "3":
                    result = BeatmapDifficulty.Normal;
                    return true;
                case "hard":
                case "5":
                    result = BeatmapDifficulty.Hard;
                    return true;
                case "expert":
                case "7":
                    result = BeatmapDifficulty.Expert;
                    return true;
                case "expertplus":
                case "9":
                    result = BeatmapDifficulty.ExpertPlus;
                    return true;
                default:
                    return false;
            }
        }
    }
}
