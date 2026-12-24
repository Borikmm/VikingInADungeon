using UnityEngine;

// Один бросок на здание и один общий бросок на ещё не спасённых помощников.
// При пересечении групп победитель занимает этаж целиком.
internal static class FloorMeeting
{
    internal const int Forge = 3;
    private static readonly string[] Keys = { "event.bjorn.", "event.archer.", "event.roger.", "event.forge." };

    internal static int Draw(CampaignRecord journey, int floor, bool forgeUnlocked)
    {
        if (!journey.Hub || Campaign.IsBoss(floor) || floor < 1 || floor > Campaign.Last)
        {
            return -1;
        }
        bool forge = forgeUnlocked && Available(journey, Forge, floor) &&
            Roll(DataBook.Int("event.forge.chance", 5));
        if (forge && DataBook.Int("event.forge.priority", 1) > 0)
        {
            return Forge;
        }
        if (floor >= DataBook.Int("rescue.first", 25) && Roll(DataBook.Int("rescue.chance", 16)))
        {
            int total = 0;
            int choice = -1;
            for (int id = 0; id < Forge; id++)
            {
                if (journey.Levels[id] > 0 || !Available(journey, id, floor))
                {
                    continue;
                }
                int weight = Mathf.Clamp(DataBook.Int(Keys[id] + "weight", 1), 0, 10000);
                total += weight;
                if (weight > 0 && Random.Range(0, total) < weight)
                {
                    choice = id;
                }
            }
            if (choice >= 0)
            {
                return choice;
            }
        }
        return forge ? Forge : -1;
    }

    private static bool Roll(int chance) => Random.Range(0, 100) < Mathf.Clamp(chance, 0, 100);

    private static bool Available(CampaignRecord journey, int id, int floor)
    {
        string key = Keys[id];
        int first = DataBook.Int(key + "first", id == Forge ? 26 : 25);
        int last = DataBook.Int(key + "last", Campaign.Last);
        int limit = DataBook.Int(key + "limit", 0);
        return first >= 1 && first <= floor && floor <= last && last <= Campaign.Last &&
            (limit == 0 || journey.Meetings[id] < limit);
    }
}
