mainApp.controller('CustomerFreightPriceController', ['$scope', '$http', function ($scope, $http) {
        var controller = 'CustomerFreightPrice';
        var weightFields = [
            { Field: 'WeightFrom', Text: '重量段起' },
            { Field: 'WeightTo', Text: '重量段止' }
        ];
        var amountFields = [
            { Field: 'ExtraWeightFrom', Text: '續重起' },
            { Field: 'BaseFee', Text: '基本運費' },
            { Field: 'ExtraWeightUnit', Text: '續重KG' },
            { Field: 'ExtraFee', Text: '加價' }
        ];
        var requiredFields = [
            { Field: 'CustType', Text: '客戶類型' },
            { Field: 'CustCode', Text: '客戶' },
            { Field: 'Supplier', Text: '供應商名稱' },
            { Field: 'JobType', Text: '作業類型' },
            { Field: 'BillingType', Text: '計費類型' },
            { Field: 'WeightRounding', Text: '重量進位方式' },
            { Field: 'WeightDecimals', Text: '重量小數位數' },
            { Field: 'StartDate', Text: '運價開始日期' },
            { Field: 'EndDate', Text: '運價結束日期' }
        ];
        var codFeeFields = [
            { Field: 'BaseAmount', Text: '代收貨款金額' },
            { Field: 'BaseFee', Text: '手續費' },
            { Field: 'ExtraAmount', Text: '每加金額' },
            { Field: 'ExtraFee', Text: '另加金額' }
        ];
        /** 顯示錯誤訊息視窗。 */
        function showError(message) {
            swal({ title: message, icon: 'error' });
        }
        /** 日期轉成後端使用的 yyyy-MM-dd，沒有日期時為 null。 */
        function formatDate(date) {
            return date ? moment(date).format('YYYY-MM-DD') : null;
        }
        /** 後端的 yyyy-MM-dd 轉成日期選擇器使用的日期。 */
        function parseDate(date) {
            return moment(date, 'YYYY-MM-DD').toDate();
        }
        /** 是否已輸入數字；輸入框空白或內容不正確時不是數字。 */
        function hasNumber(value) {
            return typeof value === 'number';
        }
        /** 只有一個選項時直接帶入。 */
        function onlyOption(options) {
            return options.length === 1 ? options[0].Value : null;
        }
        /** 將新增／修改彈窗還原成空白。 */
        function resetModal() {
            $scope.datePopups = {};
            $scope.modal = {
                form: {
                    Id: null, CustType: '', CustCode: null, Supplier: null, JobType: null, BillingType: null,
                    WeightRounding: null, WeightDecimals: null, StartDate: null, EndDate: null
                },
                details: [],
                detail: { Area: null },
                editing: null,
                appliedDecimals: null,
                loading: false,
                saving: false
            };
        }
        /** 重量加上最小重量單位：0 位小數加 1，1 位加 0.1，2 位加 0.01。 */
        function nextWeight(weight, decimals) {
            return Number((weight + Math.pow(10, -decimals)).toFixed(decimals));
        }
        /** 新增時要接在後面的重量段止：依序往後接，中間有缺少時停在缺少的位置，方便補上；沒有資料時為 0。 */
        function getConnectedWeight(area) {
            var decimals = $scope.modal.form.WeightDecimals;
            return $scope.modal.details.filter(function (item) {
                return item !== $scope.modal.editing && item.Area === area;
            }).reduce(function (last, item) {
                return item.WeightFrom === nextWeight(last, decimals) ? item.WeightTo : last;
            }, 0);
        }
        /** 清單中同地區前一筆的重量段止；沒有前一筆時為 0。 */
        function getPreviousWeight(index) {
            var area = $scope.modal.details[index].Area;
            var previous = $scope.modal.details.slice(0, index).filter(function (item) { return item.Area === area; }).pop();
            return previous ? previous.WeightTo : 0;
        }
        /** 輸入中的明細要接在後面的重量段止：修改時是清單的前一筆；新增或改成其他地區時，是該地區目前的最後一段。 */
        function getWeightBeforeInput() {
            var modal = $scope.modal;
            var area = modal.detail.Area;
            return modal.editing && modal.editing.Area === area
                ? getPreviousWeight(modal.details.indexOf(modal.editing))
                : getConnectedWeight(area);
        }
        /** 檢查重量段起是否為上一筆的重量段止加最小重量單位，回傳錯誤訊息；正確時為空字串。規則與後端 CustomerFreightPriceRules 相同。 */
        function checkWeightFrom(weightFrom, previousWeight) {
            var decimals = $scope.modal.form.WeightDecimals;
            var expected = nextWeight(previousWeight, decimals);
            if (weightFrom === expected) {
                return '';
            }
            return "\u91CD\u91CF\u6BB5\u8D77\u61C9\u70BA ".concat(expected) + (previousWeight ? "\uFF08\u4E0A\u4E00\u7B46\u91CD\u91CF\u6BB5\u6B62 ".concat(previousWeight, " + ").concat(nextWeight(0, decimals), "\uFF09") : '');
        }
        /** 明細依地區與重量排序。 */
        function sortDetails() {
            var areas = $scope.options.Areas.map(function (item) { return item.Value; });
            $scope.modal.details.sort(function (left, right) {
                return areas.indexOf(left.Area) - areas.indexOf(right.Area) || left.WeightFrom - right.WeightFrom;
            });
        }
        /** 清空輸入中的明細；保留地區並帶入下一段的重量段起，方便連續輸入。 */
        function resetDetail(area) {
            $scope.modal.editing = null;
            $scope.modal.detail = { Area: area };
            $scope.fillWeightFrom();
        }
        /** 檢查輸入中的明細，回傳錯誤訊息；正確時為空字串。 */
        function validateDetail() {
            var detail = $scope.modal.detail;
            if (!hasNumber($scope.modal.form.WeightDecimals)) {
                return '請先選擇重量小數位數';
            }
            var missing = weightFields.concat(amountFields).filter(function (item) { return !hasNumber(detail[item.Field]); })[0];
            if (missing) {
                return missing.Text + '請輸入 0 以上的數字';
            }
            var weightFromError = checkWeightFrom(detail.WeightFrom, getWeightBeforeInput());
            if (weightFromError) {
                return weightFromError;
            }
            if (Number(detail.WeightTo.toFixed($scope.modal.form.WeightDecimals)) !== detail.WeightTo) {
                return '重量段止的小數位數不可超過重量小數位數';
            }
            if (detail.WeightTo < detail.WeightFrom) {
                return '重量段止不可小於重量段起';
            }
            if (detail.ExtraFee > 0 && detail.ExtraWeightUnit === 0) {
                return '有加價時，續重KG 必須大於 0';
            }
            return '';
        }
        /** 儲存前檢查運價主檔與明細，回傳錯誤訊息；正確時為空字串。 */
        function validateForm() {
            var form = $scope.modal.form;
            var missing = requiredFields.filter(function (item) { return form[item.Field] === null || form[item.Field] === ''; })[0];
            if (missing) {
                return '請選擇' + missing.Text;
            }
            if (formatDate(form.EndDate) < formatDate(form.StartDate)) {
                return '運價結束日期不可早於運價開始日期';
            }
            if ($scope.modal.editing) {
                return '明細修改中，請先按「更新明細」或「取消修改明細」';
            }
            // 重量段起會自動帶入，不列入判斷。
            if (hasNumber($scope.modal.detail.WeightTo) || amountFields.some(function (item) { return hasNumber($scope.modal.detail[item.Field]); })) {
                return '輸入中的明細尚未加入，請先按「新增明細」或清空';
            }
            var errors = $scope.modal.details.map(function (_, index) { return $scope.getWeightFromError(index); });
            var wrongIndex = errors.map(Boolean).indexOf(true);
            if (wrongIndex >= 0) {
                return "\u7B2C ".concat(wrongIndex + 1, " \u7B46\u660E\u7D30\uFF1A").concat(errors[wrongIndex]);
            }
            return $scope.modal.details.length ? '' : '請至少新增一筆運價明細';
        }
        /** 檢查代收手續費的金額，回傳錯誤訊息；正確時為空字串。 */
        function validateCodFee(form) {
            var missing = codFeeFields.filter(function (item) { return !hasNumber(form[item.Field]); })[0];
            if (missing) {
                return missing.Text + '請輸入 0 以上的數字';
            }
            if (form.BaseAmount <= 0) {
                return '代收貨款金額必須大於 0';
            }
            return form.ExtraFee > 0 && form.ExtraAmount === 0 ? '有另加金額時，每加金額必須大於 0' : '';
        }
        /** 金額加上千分位。 */
        function formatAmount(value) {
            return value.toLocaleString('en-US');
        }
        /** 作業服務費的說明。 */
        function describeServiceFee(fee) {
            return fee.Rate + '%';
        }
        /** 櫃務費的說明。 */
        function describeContainerFee(fee) {
            return "\u6BCF\u6AC3 ".concat(formatAmount(fee.FeePerContainer), " \u5143");
        }
        /** 代收手續費的完整說明。 */
        function describeCodFee(fee) {
            var extra = fee.ExtraFee > 0 ? "\u6BCF\u52A0 ".concat(formatAmount(fee.ExtraAmount), " \u5143\u53E6\u52A0 ").concat(formatAmount(fee.ExtraFee), " \u5143") : '超過不另加';
            return "".concat(formatAmount(fee.BaseAmount), " \u5143\u5167 ").concat(formatAmount(fee.BaseFee), " \u5143\uFF0C").concat(extra);
        }
        /** 建立費用彈窗：依客戶列出全部紀錄，並新增、修改、刪除。 */
        function createFeeModal(settings) {
            var modal = {
                row: null,
                fees: [],
                form: { Id: null, StartDate: null, EndDate: null },
                loading: false,
                saving: false,
                open: function (row) {
                    modal.row = row;
                    modal.fees = [];
                    modal.cancel();
                    load();
                    $(settings.ModalId).modal('show');
                },
                edit: function (fee) {
                    modal.form = angular.extend({
                        Id: fee.Id, StartDate: parseDate(fee.StartDate), EndDate: parseDate(fee.EndDate)
                    }, pickFields(fee));
                },
                cancel: function () {
                    // 清單由新到舊，開始日期帶入最後一段結束的隔天。
                    var latest = modal.fees[0];
                    var nextDate = latest ? moment(latest.EndDate, 'YYYY-MM-DD').add(1, 'days').toDate() : null;
                    modal.form = angular.extend({
                        Id: null, StartDate: nextDate && nextDate <= $scope.dateOptions.maxDate ? nextDate : null, EndDate: null
                    }, pickFields(null));
                },
                save: function () {
                    var form = modal.form;
                    var message = validatePeriod(form) || settings.validate(form);
                    if (message) {
                        showError(message);
                        return;
                    }
                    post(settings.SaveAction, angular.extend({
                        Id: form.Id,
                        CustType: modal.row.CustType,
                        CustCode: modal.row.CustCode,
                        StartDate: formatDate(form.StartDate),
                        EndDate: formatDate(form.EndDate)
                    }, pickFields(form)), '儲存');
                },
                remove: function (fee) {
                    swal({
                        title: "\u78BA\u5B9A\u8981\u522A\u9664\u9019\u7B46".concat(settings.Name, "\u55CE\uFF1F"),
                        text: "".concat(settings.describe(fee), "\n").concat(fee.StartDate, " ~ ").concat(fee.EndDate, "\n\u522A\u9664\u5F8C\u7121\u6CD5\u5FA9\u539F\u3002"),
                        icon: 'warning',
                        buttons: ['取消', '刪除'],
                        dangerMode: true
                    }).then(function (confirmed) {
                        if (confirmed) {
                            post(settings.DeleteAction, { id: fee.Id }, '刪除');
                        }
                    });
                }
            };
            /** 取出日期以外的輸入欄位；沒有來源時全部為 null，讓輸入框清空。 */
            function pickFields(source) {
                var values = {};
                settings.Fields.forEach(function (field) { values[field] = source ? source[field] : null; });
                return values;
            }
            /** 檢查起迄日期，回傳錯誤訊息；正確時為空字串。 */
            function validatePeriod(form) {
                if (!form.StartDate || !form.EndDate) {
                    return form.StartDate ? '請選擇運價結束日期' : '請選擇運價開始日期';
                }
                return formatDate(form.EndDate) < formatDate(form.StartDate) ? '運價結束日期不可早於運價開始日期' : '';
            }
            /** 儲存或刪除，成功後重新載入清單。 */
            function post(action, data, actionName) {
                modal.saving = true;
                $http.post(Router.action(controller, action), data).then(function (response) {
                    if (response.data.status !== 'success') {
                        showError(response.data.msg || "".concat(actionName, "\u5931\u6557"));
                        return;
                    }
                    swal({ title: response.data.msg || "".concat(actionName, "\u6210\u529F"), icon: 'success' });
                    load();
                }).catch(function () {
                    showError("".concat(actionName, "\u5931\u6557\uFF0C\u8ACB\u7A0D\u5F8C\u518D\u8A66"));
                }).finally(function () {
                    modal.saving = false;
                });
            }
            /** 載入客戶的全部紀錄，並更新清單上同客戶的費用。 */
            function load() {
                var row = modal.row;
                modal.loading = true;
                $http.get(Router.action(controller, settings.ListAction), {
                    params: { custType: row.CustType, custCode: row.CustCode }
                }).then(function (response) {
                    if (response.data.status !== 'success') {
                        showError(response.data.msg || "\u8F09\u5165".concat(settings.Name, "\u5931\u6557"));
                        return;
                    }
                    // 載入期間已改開其他客戶時，不可蓋掉畫面。
                    if (modal.row !== row) {
                        return;
                    }
                    modal.fees = response.data.ReturnObject || [];
                    modal.cancel();
                    $scope.rows.forEach(function (item) {
                        if (item.CustType === row.CustType && item.CustCode === row.CustCode) {
                            item[settings.RowField] = modal.fees;
                        }
                    });
                }).catch(function () {
                    showError("\u8F09\u5165".concat(settings.Name, "\u5931\u6557\uFF0C\u8ACB\u7A0D\u5F8C\u518D\u8A66"));
                }).finally(function () {
                    modal.loading = false;
                });
            }
            return modal;
        }
        /** 建立複製彈窗：將一個客戶的運價與費用複製給其他客戶。 */
        function createCopyModal() {
            var modal = {
                row: null,
                items: [],
                customers: [],
                visibleCustomers: [],
                custType: '',
                keyword: '',
                result: null,
                loading: false,
                saving: false,
                open: function (row) {
                    modal.row = row;
                    modal.items = [];
                    modal.customers = $scope.options.Customers.filter(function (item) {
                        return item.Type !== row.CustType || item.CustCode !== row.CustCode;
                    }).map(function (item) {
                        return { Type: item.Type, CustCode: item.CustCode, CustName: item.CustName, Selected: false };
                    });
                    modal.custType = row.CustType;
                    modal.keyword = '';
                    modal.result = null;
                    modal.filterCustomers();
                    load();
                    $('#customerCopyModal').modal('show');
                },
                filterCustomers: function () {
                    var keyword = modal.keyword.trim().toUpperCase();
                    modal.visibleCustomers = modal.customers.filter(function (item) {
                        return item.Type === modal.custType && "".concat(item.CustCode, " ").concat(item.CustName).toUpperCase().indexOf(keyword) >= 0;
                    });
                },
                getSelected: function (list) {
                    return list.filter(function (item) { return item.Selected; });
                },
                getSelectedCodes: function () {
                    return modal.getSelected(modal.customers).map(function (item) { return item.CustCode; }).join('、');
                },
                isAllSelected: function (list) {
                    return list.length > 0 && list.every(function (item) { return item.Selected; });
                },
                toggleAll: function (list) {
                    var selected = !modal.isAllSelected(list);
                    list.forEach(function (item) { item.Selected = selected; });
                },
                save: function () {
                    var items = modal.getSelected(modal.items);
                    var customers = modal.getSelected(modal.customers);
                    if (!items.length || !customers.length) {
                        showError(items.length ? '請選擇要複製到的客戶' : '請選擇要複製的資料');
                        return;
                    }
                    var request = {
                        PriceIds: [], ServiceFeeIds: [], CodFeeIds: [], ContainerFeeIds: [],
                        Targets: customers.map(function (item) { return { CustType: item.Type, CustCode: item.CustCode }; })
                    };
                    items.forEach(function (item) { request[item.IdsField].push(item.Id); });
                    modal.saving = true;
                    $http.post(Router.action(controller, 'CopyToCustomers'), request).then(function (response) {
                        if (response.data.status !== 'success') {
                            showError(response.data.msg || '複製失敗');
                            return;
                        }
                        var result = response.data.ReturnObject;
                        $scope.search();
                        if (result.Skipped.length) {
                            modal.result = result;
                            return;
                        }
                        swal({ title: "\u5DF2\u8907\u88FD ".concat(result.CopiedCount, " \u7B46\u7D66 ").concat(customers.length, " \u500B\u5BA2\u6236"), icon: 'success' });
                        $('#customerCopyModal').modal('hide');
                    }).catch(function () {
                        showError('複製失敗，請稍後再試');
                    }).finally(function () {
                        modal.saving = false;
                    });
                }
            };
            /** 轉成可勾選的資料；已過期的預設不勾選。 */
            function toItems(idsField, name, list, describe) {
                var today = formatDate(new Date());
                return list.map(function (item) {
                    return {
                        IdsField: idsField, Id: item.Id, Name: name, Content: describe(item),
                        StartDate: item.StartDate, EndDate: item.EndDate, Selected: item.EndDate >= today
                    };
                });
            }
            /** 載入來源客戶的運價與費用。 */
            function load() {
                var row = modal.row;
                modal.loading = true;
                $http.get(Router.action(controller, 'GetCopySource'), {
                    params: { custType: row.CustType, custCode: row.CustCode }
                }).then(function (response) {
                    if (response.data.status !== 'success') {
                        showError(response.data.msg || '載入要複製的資料失敗');
                        return;
                    }
                    // 載入期間已改開其他客戶時，不可蓋掉畫面。
                    if (modal.row !== row) {
                        return;
                    }
                    var source = response.data.ReturnObject;
                    modal.items = toItems('PriceIds', '運價', source.Prices, function (item) { return "".concat(item.SupplierName, "\uFF0F").concat(item.JobTypeName); })
                        .concat(toItems('ServiceFeeIds', '作業服務費', source.ServiceFees, describeServiceFee))
                        .concat(toItems('CodFeeIds', '代收手續費', $scope.showCodFee ? source.CodFees : [], describeCodFee))
                        .concat(toItems('ContainerFeeIds', '櫃務費', source.ContainerFees, describeContainerFee));
                }).catch(function () {
                    showError('載入要複製的資料失敗，請稍後再試');
                }).finally(function () {
                    modal.loading = false;
                });
            }
            return modal;
        }
        $scope.dateOptions = {
            formatYear: 'yyyy',
            maxDate: new Date(2099, 11, 31),
            minDate: new Date(2000, 0, 1),
            startingDay: 0,
            showWeeks: false
        };
        $scope.rows = [];
        $scope.page = 1;
        $scope.pageSize = '10';
        $scope.isSearched = false;
        $scope.deleting = false;
        $scope.serviceFee = createFeeModal({
            Name: '作業服務費',
            ModalId: '#customerServiceFeeModal',
            ListAction: 'GetServiceFees',
            SaveAction: 'SaveServiceFee',
            DeleteAction: 'DeleteServiceFee',
            Fields: ['Rate'],
            validate: function (form) {
                return hasNumber(form.Rate) && form.Rate <= 100 ? '' : '作業服務費 % 請輸入 0 到 100 的數字';
            },
            describe: describeServiceFee,
            RowField: 'ServiceFees'
        });
        $scope.codFee = createFeeModal({
            Name: '代收手續費',
            ModalId: '#customerCodFeeModal',
            ListAction: 'GetCodFees',
            SaveAction: 'SaveCodFee',
            DeleteAction: 'DeleteCodFee',
            Fields: codFeeFields.map(function (item) { return item.Field; }),
            validate: validateCodFee,
            describe: describeCodFee,
            RowField: 'CodFees'
        });
        $scope.containerFee = createFeeModal({
            Name: '櫃務費',
            ModalId: '#customerContainerFeeModal',
            ListAction: 'GetContainerFees',
            SaveAction: 'SaveContainerFee',
            DeleteAction: 'DeleteContainerFee',
            Fields: ['FeePerContainer'],
            validate: function (form) { return hasNumber(form.FeePerContainer) ? '' : '每櫃金額請輸入 0 以上的數字'; },
            describe: describeContainerFee,
            RowField: 'ContainerFees'
        });
        $scope.copyModal = createCopyModal();
        // 游標停在數字欄位時滾動滑鼠滾輪會改變數字，滾動時先離開欄位。
        $('.customer-freight-price').on('wheel', 'input[type=number]:focus', function () { $(this).trigger('blur'); });
        $scope.describeCodFee = describeCodFee;
        resetModal();
        $scope.init = function (showCodFee) {
            $scope.showCodFee = showCodFee;
            $http.get(Router.action(controller, 'GetOptions')).then(function (response) {
                if (response.data.status !== 'success') {
                    showError(response.data.msg || '載入選項失敗');
                    return;
                }
                $scope.options = response.data.ReturnObject;
            }).catch(function () {
                showError('載入選項失敗，請重新整理頁面');
            });
            $scope.clearSearch();
        };
        $scope.clearSearch = function () {
            $scope.searchForm = { CustType: '', CustCode: null, Supplier: null, JobType: null };
            $scope.search();
        };
        $scope.search = function () {
            var form = $scope.searchForm;
            $scope.loading = true;
            $http.post(Router.action(controller, 'Search'), {
                CustType: form.CustType,
                CustCode: form.CustCode,
                Supplier: form.Supplier,
                JobType: form.JobType
            }).then(function (response) {
                if (response.data.status !== 'success') {
                    showError(response.data.msg || '查詢失敗');
                    return;
                }
                $scope.rows = response.data.ReturnObject || [];
                $scope.page = 1;
                $scope.isSearched = true;
            }).catch(function () {
                showError('查詢失敗，請稍後再試');
            }).finally(function () {
                $scope.loading = false;
            });
        };
        $scope.parsePageSize = function () {
            return parseInt($scope.pageSize, 10);
        };
        $scope.getTotalPages = function () {
            return Math.max(1, Math.ceil($scope.rows.length / $scope.parsePageSize()));
        };
        $scope.getPages = function () {
            var pages = [];
            for (var page = Math.max(1, $scope.page - 2); page <= Math.min($scope.getTotalPages(), $scope.page + 2); page++) {
                pages.push(page);
            }
            return pages;
        };
        $scope.getRecordsInfo = function () {
            var total = $scope.rows.length;
            var size = $scope.parsePageSize();
            return total === 0 ? '共 0 筆' : "\u986F\u793A\u7B2C ".concat(($scope.page - 1) * size + 1, " \u81F3 ").concat(Math.min($scope.page * size, total), " \u7B46\uFF0C\u5171 ").concat(total, " \u7B46");
        };
        $scope.changePage = function (page) {
            $scope.page = Math.min(Math.max(1, page), $scope.getTotalPages());
        };
        $scope.openCreateModal = function () {
            resetModal();
            $scope.modal.form.Supplier = onlyOption($scope.options.Suppliers);
            $scope.modal.form.BillingType = onlyOption($scope.options.BillingTypes);
            $('#customerFreightPriceModal').modal('show');
        };
        $scope.openEditModal = function (id) {
            resetModal();
            $scope.modal.loading = true;
            $http.get(Router.action(controller, 'GetDetail'), { params: { id: id } }).then(function (response) {
                var price = response.data.ReturnObject;
                if (response.data.status !== 'success' || !price) {
                    showError(response.data.msg || '載入客戶運價失敗');
                    return;
                }
                $scope.modal.form = {
                    Id: price.Id,
                    CustType: price.CustType,
                    CustCode: price.CustCode,
                    Supplier: price.Supplier,
                    JobType: price.JobType,
                    BillingType: price.BillingType,
                    WeightRounding: price.WeightRounding,
                    WeightDecimals: price.WeightDecimals,
                    StartDate: parseDate(price.StartDate),
                    EndDate: parseDate(price.EndDate)
                };
                $scope.modal.details = price.Details;
                $scope.modal.appliedDecimals = price.WeightDecimals;
                $scope.fillWeightFrom();
                $('#customerFreightPriceModal').modal('show');
            }).catch(function () {
                showError('載入客戶運價失敗，請稍後再試');
            }).finally(function () {
                $scope.modal.loading = false;
            });
        };
        $scope.deletePrice = function (row) {
            swal({
                title: "\u78BA\u5B9A\u8981\u522A\u9664\u904B\u50F9\u7DE8\u865F ".concat(row.Id, " \u55CE\uFF1F"),
                text: "".concat(row.CustCode, " ").concat(row.CustName, "\uFF0F").concat(row.SupplierName, "\uFF0F").concat(row.JobTypeName, "\n").concat(row.StartDate, " ~ ").concat(row.EndDate, "\n\u904B\u50F9\u660E\u7D30\u6703\u4E00\u8D77\u522A\u9664\uFF0C\u522A\u9664\u5F8C\u7121\u6CD5\u5FA9\u539F\u3002"),
                icon: 'warning',
                buttons: ['取消', '刪除'],
                dangerMode: true
            }).then(function (confirmed) {
                if (!confirmed) {
                    return;
                }
                $scope.deleting = true;
                $http.post(Router.action(controller, 'Delete'), { id: row.Id }).then(function (response) {
                    if (response.data.status !== 'success') {
                        showError(response.data.msg || '刪除失敗');
                        return;
                    }
                    swal({ title: response.data.msg || '刪除成功', icon: 'success' });
                    // 留在目前頁；最後一頁刪完時回到前一頁。
                    $scope.rows.splice($scope.rows.indexOf(row), 1);
                    $scope.changePage($scope.page);
                }).catch(function () {
                    showError('刪除失敗，請稍後再試');
                }).finally(function () {
                    $scope.deleting = false;
                });
            });
        };
        $scope.getAreaName = function (area) {
            var option = area && $scope.options.Areas.filter(function (item) { return item.Value === area; })[0];
            return option ? option.Text : '';
        };
        $scope.fillWeightFrom = function () {
            var decimals = $scope.modal.form.WeightDecimals;
            $scope.modal.detail.WeightFrom = hasNumber(decimals) ? nextWeight(getWeightBeforeInput(), decimals) : null;
        };
        $scope.changeWeightDecimals = function () {
            var modal = $scope.modal;
            var decimals = modal.form.WeightDecimals;
            if (!hasNumber(decimals)) {
                return;
            }
            // 最小重量單位不同，原本相接的重量段改用新的單位相接；原本就沒有相接的不更動，留給使用者修改。
            var connected = modal.details.map(function (detail, index) {
                return detail.WeightFrom === nextWeight(getPreviousWeight(index), modal.appliedDecimals);
            });
            modal.details.forEach(function (detail, index) {
                if (connected[index]) {
                    detail.WeightFrom = nextWeight(getPreviousWeight(index), decimals);
                }
            });
            modal.appliedDecimals = decimals;
            $scope.fillWeightFrom();
        };
        $scope.getWeightFromError = function (index) {
            return hasNumber($scope.modal.form.WeightDecimals)
                ? checkWeightFrom($scope.modal.details[index].WeightFrom, getPreviousWeight(index))
                : '';
        };
        $scope.saveDetail = function () {
            var message = validateDetail();
            if (message) {
                showError(message);
                return;
            }
            if ($scope.modal.editing) {
                angular.extend($scope.modal.editing, $scope.modal.detail);
            }
            else {
                $scope.modal.details.push($scope.modal.detail);
            }
            sortDetails();
            resetDetail($scope.modal.detail.Area);
        };
        $scope.editDetail = function (detail) {
            $scope.modal.editing = detail;
            $scope.modal.detail = {
                Area: detail.Area,
                WeightFrom: detail.WeightFrom,
                WeightTo: detail.WeightTo,
                ExtraWeightFrom: detail.ExtraWeightFrom,
                BaseFee: detail.BaseFee,
                ExtraWeightUnit: detail.ExtraWeightUnit,
                ExtraFee: detail.ExtraFee
            };
        };
        $scope.removeDetail = function (detail) {
            if ($scope.modal.editing === detail) {
                $scope.cancelDetail();
            }
            $scope.modal.details.splice($scope.modal.details.indexOf(detail), 1);
            // 修改其他明細時，不可更動輸入中的內容。
            if (!$scope.modal.editing) {
                $scope.fillWeightFrom();
            }
        };
        $scope.cancelDetail = function () {
            resetDetail($scope.modal.detail.Area);
        };
        $scope.save = function () {
            var message = validateForm();
            if (message) {
                showError(message);
                return;
            }
            var form = $scope.modal.form;
            var request = angular.extend({}, form, {
                StartDate: formatDate(form.StartDate),
                EndDate: formatDate(form.EndDate),
                Details: $scope.modal.details.map(function (detail) {
                    return {
                        Area: detail.Area,
                        WeightFrom: detail.WeightFrom,
                        WeightTo: detail.WeightTo,
                        ExtraWeightFrom: detail.ExtraWeightFrom,
                        BaseFee: detail.BaseFee,
                        ExtraWeightUnit: detail.ExtraWeightUnit,
                        ExtraFee: detail.ExtraFee
                    };
                })
            });
            $scope.modal.saving = true;
            $http.post(Router.action(controller, 'Save'), request).then(function (response) {
                if (response.data.status !== 'success') {
                    showError(response.data.msg || '儲存失敗');
                    return;
                }
                swal({ title: response.data.msg || '儲存成功', icon: 'success' });
                $('#customerFreightPriceModal').modal('hide');
                $scope.search();
            }).catch(function () {
                showError('儲存失敗，請稍後再試');
            }).finally(function () {
                $scope.modal.saving = false;
            });
        };
    }]);
