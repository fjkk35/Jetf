(function () {
    'use strict';

    angular.module('jetfSession', []).config(['$httpProvider', function ($httpProvider) {
        $httpProvider.interceptors.push(['$q', '$window', function ($q, $window) {
            /** 依頁面的基底網址判斷請求是否同源。 */
            function isSameOrigin(url) {
                var link = $window.document.createElement('a');
                link.href = url;
                return link.protocol === $window.location.protocol && link.host === $window.location.host;
            }

            return {
                /** 讓 MVC 能將同源的 API 請求辨識為 AJAX。 */
                request: function (config) {
                    if (isSameOrigin(config.url)) {
                        config.headers['X-Requested-With'] = 'XMLHttpRequest';
                    }
                    return config;
                },

                /** 同源 API 回傳 401 時導向登入頁，並保留呼叫端的錯誤處理流程。 */
                responseError: function (rejection) {
                    if (rejection && rejection.status === 401 && rejection.config &&
                        isSameOrigin(rejection.config.url) && !$window.__redirectingToLogin) {
                        var loginUrl = rejection.headers('X-Login-Redirect');
                        $window.__redirectingToLogin = true;
                        $window.location.href = loginUrl && isSameOrigin(loginUrl)
                            ? loginUrl
                            : Router.action('Account', 'Login');
                    }
                    return $q.reject(rejection);
                }
            };
        }]);
    }]);
})();
