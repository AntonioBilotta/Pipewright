using AntonioBilotta.Pipeline.Graph.Tests.TestDoubles;

namespace AntonioBilotta.Pipeline.Graph.Tests
{
    public class MermaidTests
    {
        private readonly RecordingEngine _engine = new();

        [Fact]
        public void ToMermaid_Linear_MatchesExpectedText()
        {
            var graph = Pipeline.For<int>(_engine)
                .ThenAsync((x, _) => Task.FromResult($"{x}"), name: "load", maxDegreeOfParallelism: 8, boundedCapacity: 100)
                .Then(text => text.Length)
                .BuildGraph();

            AssertMermaid(
                """
                flowchart LR
                  input(["Int32"])
                  n1["load<br/>Int32 → String<br/>async, x8, capacity 100"]
                  input --> n1
                  n2["step-2<br/>String → Int32<br/>x1"]
                  n1 --> n2
                  output(["Int32"])
                  n2 --> output

                """,
                graph.ToMermaid());
        }

        [Fact]
        public void ToMermaid_Branched_JoinsBothPathsAtTheNextNode()
        {
            var graph = Pipeline.For<int>(_engine)
                .Branch(
                    x => x > 0,
                    whenTrue: b => b.Then(x => x, name: "a").Then(x => x, name: "b"),
                    whenFalse: b => b.Then(x => x, name: "c"),
                    name: "positive")
                .Then(x => x, name: "join")
                .BuildGraph();

            AssertMermaid(
                """
                flowchart LR
                  input(["Int32"])
                  n1{"positive<br/>Int32"}
                  input --> n1
                  n2["a<br/>Int32 → Int32<br/>x1"]
                  n1 -->|true| n2
                  n3["b<br/>Int32 → Int32<br/>x1"]
                  n2 --> n3
                  n4["c<br/>Int32 → Int32<br/>x1"]
                  n1 -->|false| n4
                  n5["join<br/>Int32 → Int32<br/>x1"]
                  n3 --> n5
                  n4 --> n5
                  output(["Int32"])
                  n5 --> output

                """,
                graph.ToMermaid());
        }

        [Fact]
        public void ToMermaid_EmptyBranch_LinksTheForkToTheNextNode()
        {
            var graph = Pipeline.For<int>(_engine)
                .Branch(x => x < 0, whenTrue: b => b.Then(x => -x, name: "negate"), whenFalse: b => b, name: "sign")
                .BuildGraph();

            AssertMermaid(
                """
                flowchart LR
                  input(["Int32"])
                  n1{"sign<br/>Int32"}
                  input --> n1
                  n2["negate<br/>Int32 → Int32<br/>x1"]
                  n1 -->|true| n2
                  output(["Int32"])
                  n2 --> output
                  n1 -->|false| output

                """,
                graph.ToMermaid());
        }

        [Fact]
        public void ToMermaid_SpecialCharactersAndGenericTypes_AreEscaped()
        {
            var graph = Pipeline.For<Dictionary<string, int[]>>(_engine)
                .Then(map => map.Count, name: "count \"all\" <b> #1 & more")
                .BuildGraph();

            AssertMermaid(
                """
                flowchart LR
                  input(["Dictionary#lt;String, Int32[]#gt;"])
                  n1["count #quot;all#quot; #lt;b#gt; #35;1 #amp; more<br/>Dictionary#lt;String, Int32[]#gt; → Int32<br/>x1"]
                  input --> n1
                  output(["Int32"])
                  n1 --> output

                """,
                graph.ToMermaid());
        }

        [Fact]
        public void ToMermaid_Backtick_IsEscaped()
        {
            var graph = Pipeline.For<int>(_engine).Then(x => x, name: "`load` it").BuildGraph();

            Assert.Contains("n1[\"#96;load#96; it<br/>", graph.ToMermaid());
        }

        [Fact]
        public void ToMermaid_NestedTypes_ShowTheContainerWithItsOwnArguments()
        {
            AssertInputName<Container<int>.Item>("Container#lt;Int32#gt;.Item");
            AssertInputName<Container<int>.Pair<string>>("Container#lt;Int32#gt;.Pair#lt;String#gt;");
            AssertInputName<Dictionary<string, List<int>>.KeyCollection>("Dictionary#lt;String, List#lt;Int32#gt;#gt;.KeyCollection");
        }

        [Fact]
        public void ToMermaid_JaggedArrays_AreWrittenAsInCSharp()
        {
            AssertInputName<int[][,]>("Int32[][,]");
            AssertInputName<List<int[,][]>>("List#lt;Int32[,][]#gt;");
        }

        private void AssertInputName<T>(string expected) =>
            Assert.Contains($"  input([\"{expected}\"])\n", Pipeline.For<T>(_engine).Then(_ => 0).BuildGraph().ToMermaid());

        private static void AssertMermaid(string expected, string actual) =>
            Assert.Equal(expected.ReplaceLineEndings("\n"), actual);
    }
    internal sealed class Container<T>
    {
        internal sealed class Item;

        internal sealed class Pair<TOther>;
    }
}
