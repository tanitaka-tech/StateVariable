using System;
using System.Collections.Generic;
using ObservableCollections;
using R3;
using TanitakaTech.StateVariable.StateCollections;
using Xunit;

public class DictionaryNotificationTests
{
    [Fact]
    public void ElementNotificationsFollowExplicitKeyComparer()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var backing = new ObservableDictionary<string, int>(comparer);
        var state = new ObservableDictionaryState<string, int>(backing, comparer);
        state.Add("A", 1);
        var seen = new List<int>();
        using var subscription = state.ObserveElement("a").Subscribe(seen.Add);
        state.SetElement("other", 9);
        state.Replace("A", 2);
        state.Remove("A");
        state.Add("A", 3);
        state.Reset();
        Assert.Equal(new[] { 1, 2, 0, 3, 0 }, seen);
    }

    [Fact]
    public void ReentrantUpdateIsDeliveredBeforeReturning()
    {
        var state = new ObservableDictionaryState<int, int>();
        state.Add(1, 1);
        var seen = new List<int>();
        using var subscription = state.ObserveElement(1).Subscribe(value =>
        {
            seen.Add(value);
            if (value == 2) state.SetElement(1, 3);
        });
        state.SetElement(2, 20);
        state.SetElement(1, 2);
        Assert.Equal(new[] { 1, 2, 3 }, seen);
    }
}
