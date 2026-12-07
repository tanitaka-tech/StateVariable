using System;
using System.Collections.Generic;
using System.Linq;
using ObservableCollections;
using R3;

namespace TanitakaTech.StateVariable.StateCollections
{
    public class ObservableListState<TKey, TValue> :
        IStateCollectionObserver<TValue>,
        IStateCollectionElementObserver<TKey, TValue>,
        IStateCollectionModifier<TKey, TValue>
    {
        private ObservableList<TValue> ObservableList { get; }
        private Func<TKey, TValue, bool> ElementSelector { get; }

        public ObservableListState(Func<TKey, TValue, bool> elementSelector): this(new ObservableList<TValue>(), elementSelector)
        {
        }
        
        public ObservableListState(ObservableList<TValue> observableList, Func<TKey, TValue, bool> elementSelector)
        {
            ObservableList = observableList;
            ElementSelector = elementSelector;
        }

        public Observable<CollectionAddEvent<TValue>> ObserveAdd()
        {
            return ObservableList.ObserveAdd();
        }

        public Observable<CollectionRemoveEvent<TValue>> ObserveRemove()
        {
            return ObservableList.ObserveRemove();
        }

        public Observable<CollectionReplaceEvent<TValue>> ObserveReplace()
        {
            return ObservableList.ObserveReplace();
        }

        public Observable<CollectionMoveEvent<TValue>> ObserveMove()
        {
            return ObservableList.ObserveMove();
        }

        public Observable<Unit> ObserveReset()
        {
            return ObservableList.ObserveReset().AsUnitObservable();
        }

        public Observable<int> ObserveCountChanged()
        {
            return ObservableList.ObserveCountChanged();
        }

        public Observable<TValue> ObserveElement(TKey id)
        {
            var replaceObservable = ObservableList.ObserveReplace()
                .Where(e => ElementSelector(id, e.NewValue))
                .Select(e => e.NewValue);
            var resetObservable = ObservableList.ObserveReset()
                .Select(_ => (TValue)default);
            var addObservable = ObservableList.ObserveAdd()
                .Where(e => ElementSelector(id, e.Value))
                .Select(e => e.Value);
            var removeObservable = ObservableList.ObserveRemove()
                .Where(e => ElementSelector(id, e.Value))
                .Select(_ => (TValue)default);

            return Observable.Merge(replaceObservable, resetObservable, addObservable, removeObservable)
                .Prepend(ReadElement(id))
                .DistinctUntilChanged();
        }

        public TValue ReadElement(TKey id)
        {
            FindIndex(id, out var element);
            return element;
        }

        public ElementReadResult TryReadElement(TKey id, out TValue element1)
        {
            return FindIndex(id, out element1) >= 0 ? ElementReadResult.Success : ElementReadResult.NotFound;
        }

        private int FindIndex(TKey id, out TValue value)
        {
            int index = 0;
            foreach (var item in ObservableList)
            {
                if (ElementSelector(id, item))
                {
                    value = item;
                    return index;
                }
                index++;
            }
            value = default;
            return -1;
        }

        public IEnumerable<TValue> ReadAllElements()
        {
            return ObservableList;
        }

        public void SetElement(TKey id, TValue newElement)
        {
            lock (ObservableList.SyncRoot)
            {
                SetAt(FindIndex(id, out _), newElement);
            }
        }

        public void SetElementWithPrevious(TKey id, Func<(bool hasPreviousValue, TValue previousElement), TValue> newElementSelector)
        {
            int count;
            int index;
            TValue previous;
            lock (ObservableList.SyncRoot)
            {
                count = ObservableList.Count;
                index = FindIndex(id, out previous);
            }

            var value = newElementSelector((index >= 0, previous));
            lock (ObservableList.SyncRoot)
            {
                // The selector may add, move or remove entries before committing the result.
                if (ObservableList.Count != count || (index >= 0 && !ElementSelector(id, ObservableList[index])))
                {
                    index = FindIndex(id, out _);
                }
                SetAt(index, value);
            }
        }

        private void SetAt(int index, TValue value)
        {
            if (index < 0)
            {
                ObservableList.Add(value);
            }
            else
            {
                ObservableList[index] = value;
            }
        }

        public void Add(TKey id, TValue newElement)
        {
            ObservableList.Add(newElement);
        }

        public void Remove(TKey id)
        {
            lock (ObservableList.SyncRoot)
            {
                var index = FindIndex(id, out _);
                if (index >= 0)
                {
                    ObservableList.RemoveAt(index);
                }
            }
        }

        public void Replace(TKey id, TValue newElement)
        {
            SetElement(id, newElement);
        }

        public void Reset(IEnumerable<KeyValuePair<TKey, TValue>> newCollection)
        {
            ObservableList.Clear();
            if (newCollection == null)
            {
                return;
            }
            
            // NOTE: AddRangeを使うと要素がnullになることがあるため、Addで追加
            var addRange = newCollection.Select(pair => pair.Value).ToList();
            foreach (var value in addRange)
            {
                ObservableList.Add(value);
            }
        }

        public void Reset()
        {
            ObservableList.Clear();
        }
    }
}