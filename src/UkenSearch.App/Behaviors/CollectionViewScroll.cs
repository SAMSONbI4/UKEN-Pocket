namespace UkenSearch.App.Behaviors;

// Scrolling belongs to the view. The ViewModel requests it without holding a control.
public static class CollectionViewScroll
{
    public static readonly BindableProperty ToStartRequestProperty = BindableProperty.CreateAttached(
        "ToStartRequest", typeof(int), typeof(CollectionViewScroll), 0,
        propertyChanged: (bindable, _, _) =>
        {
            if (bindable is not CollectionView view) return;
            view.Dispatcher.Dispatch(() =>
            {
                if (view.Handler is not null && view.ItemsSource is System.Collections.ICollection { Count: > 0 })
                    view.ScrollTo(0, position: ScrollToPosition.Start, animate: false);
            });
        });

    public static int GetToStartRequest(BindableObject view) => (int)view.GetValue(ToStartRequestProperty);
    public static void SetToStartRequest(BindableObject view, int value) => view.SetValue(ToStartRequestProperty, value);
}
