using System;
using System.Runtime.InteropServices;
using Unity.Burst;

namespace Strait
{
    // One search at a time per battlefield. All state belongs to the grid.
    // The same integer search runs with or without Burst. Preserve neighbour
    // order and heap tie breaks so a replay or a peer takes the same route.
    [BurstCompile]
    internal sealed class RouteSearch
    {
        struct Node { public int previous, cost, stamp, index; }
        struct Entry { public int cell, key; }
        struct Query
        {
            public int width, height, start, target, margin, stamp, live, delayCount, estimateWeight, crossings, waitWeight;
#if UNITY_EDITOR
            public int visited;
#endif
        }

        readonly int width, height;
        readonly Node[] nodes;
        readonly Entry[] heap;
        readonly byte[] clearance, price, traffic, passage;
        // A full-width formation cannot use narrow inside bends at the
        // same speed as a few scouts. Select a second shore table only for
        // margin-six routes. Keep real queue costs in g; a weighted terrain
        // heuristic should not amplify a temporary crossing queue as well.
        internal ushort[] columns;
        readonly int[] emptyDemand=new int[11];
#if UNITY_EDITOR
        int queueWeight=80;
#else
        const int queueWeight=80;
#endif
        int stamp;
        readonly ushort[] distances,crossings;
#if UNITY_EDITOR
        int estimateWeight=125;
        internal Action<int,int,int,int,int,int> inspect=null;
#else
        const int estimateWeight=125;
#endif

        public RouteSearch(int width, int height, byte[] clearance, byte[] price, byte[] traffic, byte[] passage, ushort[] distances=null,ushort[] crossings=null)
        {
            int count = checked(width * height);
            if (width < 1 || height < 1 || clearance.Length != count || price.Length != count ||
                traffic.Length != count || passage.Length != count)
                throw new ArgumentException("Inconsistent navigation grid");
            if (distances!=null&&distances.Length!=count*16)
                throw new ArgumentException("Inconsistent distance field");
            banks=crossings!=null&&crossings.Length==(count+66)*11?5:3;
            if(crossings!=null&&crossings.Length!=(count+(banks+1)*11)*11)
                throw new ArgumentException("Inconsistent crossing table");
            this.crossings=crossings;
            this.distances=distances;
            this.width = width;
            this.height = height;
            this.clearance = clearance;
            this.price = price;
            this.traffic = traffic;
            this.passage = passage;
            nodes = new Node[count];
            heap = new Entry[count];
        }

        // The public survey stores walking costs to each entrance on a
        // given bank. Price the ten crossings once per query. An approach
        // can reach the objective directly or go via the third headland.
        // This is a search hint only, never a restriction on the grid.
        readonly int banks;
        readonly int[] onwards=new int[132];
        bool WeighCrossings(int start,int target,int[] delay,ushort[] crossings,int waitWeight){
            if(crossings==null||delay==null||delay.Length!=11||estimateWeight<=0)return false;
            if(banks==5)return WeighDelta(start,target,delay,crossings,waitWeight);
            int goal=(target+44)*11;
            int a=crossings[(start+44)*11],b=crossings[goal];
            if(a==b||a<1||b<1||a>3||b>3)return false;
            onwards[0]=b;
            for(int k=1;k<=10;k++){
                int i=11*k;
                onwards[k]=(crossings[i+3]+(delay[k]*waitWeight+50)/100)*crossings[i+2]+9;
            }
            for(int k=1;k<=10;k++){
                int i=11*k;
                for(int end=0;end<2;end++){
                    int bank=crossings[i+end];
                    int other=crossings[i+1-end];
                    int tail=crossings[goal+k];
                    if(bank!=b){
                        tail=65535;
                        int row=(bank*11+k)*11;
                        for(int h=1;h<=10;h++){
                            int final=crossings[goal+h];
                            if(final==65535)continue;
                            tail=Math.Min(tail,crossings[row+h]+onwards[h]+final);
                        }
                    }
                    onwards[44+bank*11+k]=tail;
                    onwards[other*11+k]=tail+onwards[k];
                }
            }
            return true;
        }

        // Ten crossings form a ring around the lagoon. Work backwards
        // from the goal on a graph of twenty shoreside entrances. The cost
        // of walking between entrances is baked. Queue delay and the costs
        // of traversing a bridge or ford are evaluated for this order.
        bool WeighDelta(int start,int target,int[] delay,ushort[] survey,int rate){
            const int size=66;
            int goal=(target+size)*11;
            int a=survey[(start+size)*11],b=survey[goal];
            if(a==b||a<1||b<1||a>5||b>5)return false;
            onwards[0]=b;
            // The first half prices a crossing in the given direction.
            // The second half stores the cheapest remaining cost on foot.
            for(int i=11;i<size*2;i++)onwards[i]=65535;
            for(int k=1;k<=10;k++){
                int i=k*11;
                onwards[k]=(survey[i+3]+(delay[k]*rate+50)/100)*survey[i+2]+9;
                onwards[size+b*11+k]=survey[goal+k];
            }
            for(int pass=0;pass<5;pass++){
                bool changed=false;
                for(int k=1;k<=10;k++)for(int end=0;end<=1;end++){
                    int bank=survey[k*11+end]*11,other=survey[k*11+1-end]*11;
                    int cost=onwards[size+other+k]+onwards[k];
                    if(cost>=onwards[bank+k])continue;
                    onwards[bank+k]=cost;
                    int row=(bank+k)*11;
                    for(int h=1;h<=10;h++){
                        int next=cost+survey[row+h];
                        if(next>=onwards[size+bank+h])continue;
                        onwards[size+bank+h]=next;
                        changed=true;
                    }
                }
                if(!changed)break;
            }
            return true;
        }

        public int Previous(int at) => nodes[at].previous;

        public int Find(int start, int target, int margin, bool live, int[] delay)
        {
            if ((uint)start >= nodes.Length) throw new ArgumentOutOfRangeException(nameof(start));
            if ((uint)target >= nodes.Length) throw new ArgumentOutOfRangeException(nameof(target));
            if (stamp == int.MaxValue)
            {
                Array.Clear(nodes, 0, nodes.Length);
                stamp = 0;
            }
            bool wide=margin==6&&columns!=null;
            var survey=wide?columns:crossings;
            if(wide&&delay==null)delay=emptyDemand;
            int rate=wide?queueWeight:100;
            var query = new Query {
                width = width, height = height, start = start, target = target,
                stamp = ++stamp, margin = margin, live = live ? 1 : 0,
                estimateWeight = distances==null?0:estimateWeight,
                crossings = WeighCrossings(start,target,delay,survey,rate)?banks:0, waitWeight=rate,
                delayCount = delay?.Length ?? 0
            };
            int zero = 0;
            ushort empty = 0;
            ref ushort firstValue=ref (query.estimateWeight==0?ref empty:ref distances[0]);
            ref ushort firstGate=ref (query.crossings==0?ref empty:ref survey[0]);
            ref int firstDelay = ref (query.delayCount == 0 ? ref zero : ref delay[0]);
            // Pass only references to live storage. Views never escape this
            // synchronous call. No per-order allocation, job fence or copy.
            int answer=Search(ref query, ref nodes[0], ref heap[0], ref clearance[0], ref price[0],
                          ref traffic[0], ref passage[0], ref firstDelay, ref firstValue, ref firstGate, ref onwards[0]);
#if UNITY_EDITOR
            if(inspect!=null){
                int congestion=0;
                if(delay!=null)for(int i=0;i<delay.Length;i++)congestion+=delay[i];
                inspect(start,target,margin,congestion,query.visited,nodes[answer].cost);
            }
#endif
            return answer;
        }

        static int Estimate(int dx, int dz)
        {
            int x = Math.Abs(dx), z = Math.Abs(dz);
            return x >= z ? 10 * x + 4 * z : 10 * z + 4 * x;
        }

        // On a coast, a nearby point across a bay can mean a long journey.
        // Select three well-aligned landmarks for this query. Their distance
        // differences follow the roads and waterline and cost only three reads
        // per neighbour. The ordinary estimate is retained for older maps.
        ref struct Potential
        {
            public ReadOnlySpan<ushort> field;
            public int a,b,c,toA,toB,toC,weight,waitWeight,banks,rows;

            public void Choose(int start,int target,int cells)
            {
                int first=-1,second=-1,third=-1;
                for (int i=0;i<field.Length;i+=cells)
                {
                    int gap=Math.Abs(field[i+start]-field[i+target]);
                    if (gap<=third) continue;
                    if (gap>first)
                    {
                        c=b;third=second;b=a;second=first;a=i;first=gap;
                    }
                    else if (gap>second){c=b;third=second;b=i;second=gap;}
                    else {c=i;third=gap;}
                }
                toA=field[a+target];toB=field[b+target];toC=field[c+target];
            }
            // A gate may be available only from the other bank.
            // The packed rows contain 65535 for an unreachable entrance.
            public ReadOnlySpan<ushort> gates;
            public ReadOnlySpan<int> tails,wait;
            int Via(int cell){
                int row=(cell+rows)*11;
                int bank=gates[row];
                if(bank==tails[0]||bank==0)return 0;
                if(bank<=banks){
                    int b=bank*11;
                    int best=65535;
                    for(int k=1;k<=10;k++){
                        int value=gates[row+k];
                        if(value!=65535)best=Math.Min(best,value+tails[b+k]);
                    }
                    return best==65535?0:best;
                }
                int id=bank-banks,info=11*id;
                int step=gates[info+3]+(wait[id]*waitWeight+50)/100;
                int toA=tails[rows+gates[info]*11+id]+step*gates[row+1];
                int toB=tails[rows+gates[info+1]*11+id]+step*gates[row+2];
                return Math.Min(toA,toB)+9;
            }

            public int At(int cell,int dx,int dz)
            {
                int value=Estimate(dx,dz);
                if (weight<=0) return value;
                int h=Math.Max(Math.Abs(field[a+cell]-toA),Math.Abs(field[b+cell]-toB));
                h=Math.Max(h,Math.Abs(field[c+cell]-toC));
                if(tails.Length>0)h=Math.Max(h,Via(cell));
                return Math.Max(value,h)*weight/100;
            }
        }

        // A cell has at most one entry, including when its key decreases.
        // Only visited cells need a stamp and an index. A negative index
        // means the cell is closed for this particular search.
        ref struct Frontier
        {
            public Span<Node> nodes;
            public Span<Entry> entries;
            public int count;

            public void Push(int cell, int key, int at)
            {
                while (at > 0)
                {
                    int parent = (at - 1) / 2;
                    var v = entries[parent];
                    if (v.key <= key) break;
                    entries[at] = v;
                    nodes[v.cell].index = at;
                    at = parent;
                }
                entries[at] = new Entry { cell = cell, key = key };
                nodes[cell].index = at;
            }

            public Entry Pop()
            {
                var first = entries[0];
                var last = entries[--count];
                nodes[first.cell].index = -1;
                if (count == 0) return first;
                int at = 0;
                while (at * 2 + 1 < count)
                {
                    int child = at * 2 + 1;
                    if (child + 1 < count && entries[child + 1].key < entries[child].key) child++;
                    var v = entries[child];
                    if (last.key <= v.key) break;
                    entries[at] = v;
                    nodes[v.cell].index = at;
                    at = child;
                }
                entries[at] = last;
                nodes[last.cell].index = at;
                return first;
            }
        }

        [BurstCompile(CompileSynchronously = true)]
        static int Search(ref Query query, ref Node firstNode, ref Entry firstEntry,
                          ref byte room, ref byte cost, ref byte heat, ref byte gate, ref int wait, ref ushort firstValue,
                          ref ushort firstGate, ref int firstTail)
        {
            int width = query.width, height = query.height, n = width * height;
            var nodes = MemoryMarshal.CreateSpan(ref firstNode, n);
            var open = new Frontier { nodes = nodes, entries = MemoryMarshal.CreateSpan(ref firstEntry, n) };
            var clearance = MemoryMarshal.CreateReadOnlySpan(ref room, n);
            var price = MemoryMarshal.CreateReadOnlySpan(ref cost, n);
            var traffic = MemoryMarshal.CreateReadOnlySpan(ref heat, n);
            var passage = MemoryMarshal.CreateReadOnlySpan(ref gate, n);
            var delay = MemoryMarshal.CreateReadOnlySpan(ref wait, query.delayCount);

            int generation = query.stamp, margin = query.margin;
            int start = query.start, best = start;
            int goalX = query.target % width, goalY = query.target / width;
            var hint=new Potential{weight=query.estimateWeight,waitWeight=query.waitWeight};
            if (hint.weight>0)
            {
                hint.field=MemoryMarshal.CreateReadOnlySpan(ref firstValue,n*16);
                hint.Choose(start,query.target,n);
            }
            if(query.crossings!=0){
                hint.banks=query.crossings;hint.rows=(query.crossings+1)*11;
                hint.gates=MemoryMarshal.CreateReadOnlySpan(ref firstGate,(n+hint.rows)*11);
                hint.tails=MemoryMarshal.CreateReadOnlySpan(ref firstTail,hint.rows*2);
                hint.wait=delay;
            }
            int score = hint.At(start,start % width - goalX, start / width - goalY);
            nodes[start] = new Node { previous = start, stamp = generation };
            open.Push(start, score, open.count++);
#if UNITY_EDITOR
            int visited=0;
#endif
            while (open.count > 0)
            {
#if UNITY_EDITOR
                visited++;
#endif
                var nearest = open.Pop();
                int i = nearest.cell, paid = nodes[i].cost, d = nearest.key - paid;
                if (d < score)
                {
                    score = d;
                    best = i;
                    if (d == 0) break;
                }
                int y = i / width, x = i - y * width;
                // Clearance of two guarantees a free, in-bounds ring.
                // At a wall or the map edge, never cut through a corner.
                bool border = clearance[i] < 2;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx | dy) == 0) continue;
                    int j = i + dy * width + dx;
                    bool diagonal = dx * dy != 0;
                    if (border && ((uint)(x + dx) >= width || (uint)(y + dy) >= height ||
                        clearance[j] == 0 || diagonal && (clearance[i + dy * width] == 0 || clearance[i + dx] == 0)))
                        continue;
                    ref var node = ref nodes[j];
                    bool fresh = node.stamp != generation;
                    if (!fresh && (node.index < 0 || node.cost <= paid + (diagonal ? 13 : 9))) continue;
                    int space = clearance[j], step = price[j];
                    if (margin > space) step += (margin - space) * 2 + (space == 1 ? 5 : 0);
                    int g = paid + (diagonal ? (step * 14 + 5) / 10 : step);
                    if (query.live != 0)
                    {
                        int trafficCost = traffic[j];
                        g += trafficCost == 255 ? 2400 : trafficCost;
                    }
                    if (delay.Length > 0 && passage[j] < delay.Length) g += delay[passage[j]];
                    if (!fresh && g >= node.cost) continue;
                    // A decrease-key changes only the trip so far. The
                    // landmark and crossing estimate for this cell is
                    // identical to the one already stored in the heap.
                    int remaining = fresh ? hint.At(j,x + dx - goalX,y + dy - goalY)
                                          : open.entries[node.index].key - node.cost;
                    node.previous = i;
                    node.stamp = generation;
                    node.cost = g;
                    open.Push(j, g + remaining, fresh ? open.count++ : node.index);
                }
            }
#if UNITY_EDITOR
            query.visited=visited;
#endif
            return best;
        }
    }
}
