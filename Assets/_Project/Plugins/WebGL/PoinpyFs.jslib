// Đẩy hệ file ảo (/idbfs) xuống IndexedDB. C# gọi qua WebGLFsSync; kết quả trả về bằng SendMessage
// (chuỗi rỗng = thành công, khác rỗng = thông báo lỗi).
mergeInto(LibraryManager.library, {
  PoinpyFs_Sync: function (gameObjectNamePtr, methodNamePtr) {
    var gameObjectName = UTF8ToString(gameObjectNamePtr);
    var methodName = UTF8ToString(methodNamePtr);

    function done(message) {
      try {
        SendMessage(gameObjectName, methodName, message);
      } catch (e) {
        console.error('[PoinpyFs] SendMessage failed', e);
      }
    }

    try {
      if (typeof FS === 'undefined' || !FS.syncfs) {
        console.error('[PoinpyFs] FS.syncfs is not available');
        done('FS.syncfs is not available');
        return;
      }
      FS.syncfs(false, function (err) {
        if (err) console.error('[PoinpyFs] syncfs failed', err);
        done(err ? String(err.message || err) : '');
      });
    } catch (e) {
      console.error('[PoinpyFs] syncfs threw', e);
      done(String(e));
    }
  }
});
