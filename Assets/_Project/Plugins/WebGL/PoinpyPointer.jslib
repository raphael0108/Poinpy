// Bắt con trỏ (chuột/chạm/bút) thẳng từ Pointer Events của trình duyệt, theo pixel CSS so với canvas.
// C# (WebGLPointerSource) tự quy đổi sang pixel canvas = cùng hệ Screen.width/height mà bàn tay hướng dẫn dùng để vẽ,
// nên cú kéo không phụ thuộc cách Unity quy đổi devicePixelRatio cho Input.
// Mỗi sự kiện = 6 số float: id, phase (0 Began, 1 Moved, 2 Ended, 3 Canceled), x, y (CSS px từ góc trên-trái canvas), rộng, cao CSS của canvas.
var PoinpyPointerLib = {
  $PoinpyPointer: { queue: [], down: {}, attached: false, maxFloats: 6 * 512 },

  PoinpyPointer_Attach: function () {
    if (PoinpyPointer.attached) return 1;
    var canvas = Module['canvas'];
    if (!canvas) return 0;
    PoinpyPointer.attached = true;
    canvas.style.touchAction = 'none';

    function idOf(e) { return e.pointerType === 'mouse' ? -1 : e.pointerId; }
    function push(id, phase, e) {
      var r = canvas.getBoundingClientRect();
      var q = PoinpyPointer.queue;
      q.push(id, phase, e.clientX - r.left, e.clientY - r.top, r.width, r.height);
      if (q.length > PoinpyPointer.maxFloats) q.splice(0, q.length - PoinpyPointer.maxFloats);
    }
    function end(phase) {
      return function (e) {
        var id = idOf(e);
        if (!PoinpyPointer.down[id]) return;
        delete PoinpyPointer.down[id];
        push(id, phase, e);
      };
    }

    canvas.addEventListener('pointerdown', function (e) {
      if (e.pointerType === 'mouse' && e.button !== 0) return;
      var id = idOf(e);
      PoinpyPointer.down[id] = true;
      push(id, 0, e);
    }, true);
    window.addEventListener('pointermove', function (e) {
      var id = idOf(e);
      if (PoinpyPointer.down[id]) push(id, 1, e);
    }, true);
    window.addEventListener('pointerup', end(2), true);
    window.addEventListener('pointercancel', end(3), true);
    window.addEventListener('blur', function () {
      var r = canvas.getBoundingClientRect();
      for (var key in PoinpyPointer.down) {
        PoinpyPointer.queue.push(Number(key), 3, 0, 0, r.width, r.height);
      }
      PoinpyPointer.down = {};
    });
    return 1;
  },

  PoinpyPointer_Drain: function (buffer, maxFloats) {
    var q = PoinpyPointer.queue;
    var n = Math.min(q.length, maxFloats - maxFloats % 6);
    var base = buffer >> 2;
    for (var i = 0; i < n; i++) HEAPF32[base + i] = q[i];
    q.splice(0, n);
    return n / 6;
  },

  // 5 số: rộng/cao CSS của canvas, canvas.width/height (pixel thật), window.devicePixelRatio.
  PoinpyPointer_Info: function (buffer) {
    var canvas = Module['canvas'];
    var base = buffer >> 2;
    var r = canvas ? canvas.getBoundingClientRect() : { width: 0, height: 0 };
    HEAPF32[base] = r.width;
    HEAPF32[base + 1] = r.height;
    HEAPF32[base + 2] = canvas ? canvas.width : 0;
    HEAPF32[base + 3] = canvas ? canvas.height : 0;
    HEAPF32[base + 4] = window.devicePixelRatio || 1;
  }
};

autoAddDeps(PoinpyPointerLib, '$PoinpyPointer');
mergeInto(LibraryManager.library, PoinpyPointerLib);
