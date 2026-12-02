(function () {
  "use strict";

  var copyButton = document.getElementById("copy");
  var command = document.getElementById("command");

  function fallbackCopy(text) {
    var area = document.createElement("textarea");
    area.value = text;
    area.setAttribute("readonly", "readonly");
    area.style.position = "fixed";
    area.style.opacity = "0";
    document.body.appendChild(area);
    area.select();
    try {
      document.execCommand("copy");
      copied();
    } catch (error) {
      copyButton.textContent = "Select the text to copy";
    }
    document.body.removeChild(area);
  }

  function copied() {
    copyButton.textContent = "Copied";
    window.setTimeout(function () {
      copyButton.textContent = "Copy command";
    }, 1500);
  }

  if (copyButton && command) {
    copyButton.addEventListener("click", function () {
      var text = command.textContent.replace(/\s+/g, " ").trim();
      if (text.indexOf("$ ") === 0) {
        text = text.substring(2);
      }
      if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(text).then(copied, function () {
          fallbackCopy(text);
        });
      } else {
        fallbackCopy(text);
      }
    });
  }
})();
