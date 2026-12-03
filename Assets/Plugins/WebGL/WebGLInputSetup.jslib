// WebGL 输入修补：
// 1) 屏蔽游戏画面上的右键菜单 —— 本项目用右键召唤魔杖，浏览器菜单会把后续点击吃掉；
// 2) 点击后把焦点交给 canvas，键盘输入才稳定。
mergeInto(LibraryManager.library, {
  Fireball_DisableContextMenu: function () {
    try {
      document.addEventListener('contextmenu', function (event) {
        var target = event && event.target;
        if (!target) return;
        var canvas = document.querySelector('#unity-canvas');
        if (canvas && (target === canvas || (canvas.contains && canvas.contains(target)))) {
          event.preventDefault();
          return false;
        }
      }, true);
    } catch (e) {
      // 忽略：浏览器环境异常不应影响游戏
    }
  },

  Fireball_FocusCanvas: function () {
    try {
      var canvas = document.querySelector('#unity-canvas');
      if (canvas) canvas.focus();
    } catch (e) {}
  }
});
