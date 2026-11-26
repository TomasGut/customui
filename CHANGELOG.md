# Changelog

All notable changes to this package will be documented in this file.

## [1.6.0]

### Added
- `InlineDictionaryAttribute` draws a serialized `Dictionary<TKey, TValue>` inline like `InlineListAttribute`, with key | value rows sorted by key like Unity's built-in view, no element labels, no reorder handles and markers on duplicate and null keys.

### Changed
- Minimum supported Unity version raised to 6000.6.
- `com.unity.ugui` dependency updated to 2.6.0.
- `InlineListDrawer` uses `GetEntityId()` instead of the deprecated `GetInstanceID()`.
- `InlineListDrawer` exposes `protected virtual` hooks (collection check, array property, element drawing and height, draggable flag) so other inline drawers can extend it.
- `CustomScrollViewBase` and `CustomGridViewBase` implement `maxWidth` and `maxHeight` required by the updated `ILayoutElement` interface.

### Breaking
- `InlineListAttribute` now derives from `PropertyAttribute` (with `applyToCollection: true`) instead of `PropertyCollectionAttribute`.

## [1.0.0]

### Added
- Initial release.