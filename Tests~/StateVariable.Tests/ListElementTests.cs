using System.Collections.Generic;
using R3;
using TanitakaTech.StateVariable.StateCollections;
using Xunit;

public class ListElementTests
{
    [Fact]
    public void MissingValueAndPresentDefaultAreDistinct()
    {
        var state = new ObservableListState<int, int>((key, item) => key == item);
        Assert.Equal(ElementReadResult.NotFound, state.TryReadElement(0, out _));
        state.SetElementWithPrevious(0, previous => { Assert.False(previous.hasPreviousValue); return 0; });
        Assert.Equal(ElementReadResult.Success, state.TryReadElement(0, out int value));
        Assert.Equal(0, value);
        state.Remove(1);
        Assert.Equal(new[] { 0 }, state.ReadAllElements());
    }

    [Fact]
    public void KeyOperationsUseFirstMatchingIndex()
    {
        var state = new ObservableListState<char, string>((key, item) => item[0] == key);
        foreach (var item in new[] { "a0", "b1", "b2" }) state.Add(item[0], item);
        var indices = new List<int>();
        using var replaced = state.ObserveReplace().Subscribe(e => indices.Add(e.Index));
        using var removed = state.ObserveRemove().Subscribe(e => indices.Add(e.Index));
        state.SetElement('b', "b3");
        state.Remove('b');
        Assert.Equal(new[] { 1, 1 }, indices);
        Assert.Equal(new[] { "a0", "b2" }, state.ReadAllElements());
    }

    [Fact]
    public void SelectorMayRemoveAnEarlierItem()
    {
        var state = new ObservableListState<int, int>((key, item) => key == item);
        state.Add(1, 1);
        state.Add(2, 2);
        state.SetElementWithPrevious(2, previous =>
        {
            Assert.Equal((true, 2), previous);
            state.Remove(1);
            return 3;
        });
        Assert.Equal(new[] { 3 }, state.ReadAllElements());
    }

    [Fact]
    public void SelectorMayAddTheMissingKey()
    {
        var state = new ObservableListState<char, string>((key, item) => key == item[0]);
        state.SetElementWithPrevious('a', previous =>
        {
            Assert.False(previous.hasPreviousValue);
            state.Add('a', "a1");
            return "a2";
        });
        Assert.Equal(new[] { "a2" }, state.ReadAllElements());
    }

    [Fact]
    public void IndexedSetKeepsEqualEarlierElement()
    {
        var state = new ObservableSimpleListState<string>();
        state.Add(0, "equal");
        state.Add(1, "equal");
        int index = -1;
        using var sub = state.ObserveReplace().Subscribe(e => index = e.Index);
        state.SetElement(1, "new");
        Assert.Equal(1, index);
        Assert.Equal(new[] { "equal", "new" }, state.ReadAllElements());
    }
}
