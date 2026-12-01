using System;

namespace Janhyang
{
    // 스팀 글로벌 출시용 한/영 실시간 언어 전환 헬퍼
    public static class Loc
    {
        public static volatile bool English;

        public static string T(string ko, string en)
        {
            return English ? en : ko;
        }
    }
}
