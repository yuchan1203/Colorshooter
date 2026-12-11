// SaveStore(웹 빌드)의 브라우저 localStorage 창구. 저장소가 막힌 환경에서는 예외 대신 실패 값을 돌려준다.
mergeInto(LibraryManager.library, {
  // 값이 없거나 읽지 못하면 null(C#에서 null 문자열)
  SaveStore_Get: function (keyPtr) {
    var value = null;
    try { value = window.localStorage.getItem(UTF8ToString(keyPtr)); } catch (e) { value = null; }
    if (value === null) return null;
    var size = lengthBytesUTF8(value) + 1;
    var buffer = _malloc(size);
    stringToUTF8(value, buffer, size);
    return buffer;
  },

  // 1 성공, 0 실패(저장소 차단·용량 초과)
  SaveStore_Set: function (keyPtr, valuePtr) {
    try {
      window.localStorage.setItem(UTF8ToString(keyPtr), UTF8ToString(valuePtr));
      return 1;
    } catch (e) {
      return 0;
    }
  },

  SaveStore_Delete: function (keyPtr) {
    try { window.localStorage.removeItem(UTF8ToString(keyPtr)); } catch (e) { }
  }
});
