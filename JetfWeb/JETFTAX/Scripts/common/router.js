/*
 * 組出網站內的網址，例如 Router.action('SearchCargo', 'Index') 得到 /SearchCargo/Index。
 * 網站根目錄由載入標籤的 data-base-url 帶入，網站放在子目錄時也適用。
 */
(function () {
    'use strict';

    var baseUrl = document.currentScript.getAttribute('data-base-url');

    window.Router = {
        action: function (controller, action) {
            return baseUrl + controller + '/' + action;
        }
    };
}());
