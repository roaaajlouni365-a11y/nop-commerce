(() => {
  const form = document.getElementById('tick-ai-form');
  const status = document.getElementById('tick-ai-status');
  const results = document.getElementById('tick-ai-results');
  const isArabic = document.documentElement.lang.toLowerCase().startsWith('ar');
  const L = (ar, en) => isArabic ? ar : en;
  function element(tag, text, className) { const node = document.createElement(tag); if (text) node.textContent = text; if (className) node.className = className; return node; }
  form.addEventListener('submit', async event => {
    event.preventDefault(); if (!form.reportValidity()) return;
    const button = form.querySelector('button'); button.disabled = true;
    status.textContent = L('المساعد يقارن الساعات…', 'Comparing watches…');
    results.setAttribute('aria-busy', 'true');
    try {
      const response = await fetch('/tick-assistant/recommend', { method: 'POST', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': form.querySelector('[name="__RequestVerificationToken"]').value }, body: JSON.stringify({ message: document.getElementById('tick-message').value, budget: Number(document.getElementById('tick-budget').value), category: document.getElementById('tick-category').value }) });
      const data = await response.json(); if (!response.ok) throw new Error(data.error || L('تعذر إكمال الطلب. حاول مرة أخرى.', 'Could not complete the request. Please try again.'));
      results.replaceChildren(); status.textContent = data.message;
      if (data.aiUsed) results.append(element('span', L('اقتراحات AI من كتالوج TICK', 'AI picks from the TICK catalog'), 'tick-ai-label'));
      for (const product of data.products) {
        const article = element('article', '', 'tick-recommendation'); const img = element('img'); img.src = product.image; img.alt = product.name;
        const body = element('div'); body.append(element('h2', product.name), element('strong', new Intl.NumberFormat(isArabic ? 'ar-JO' : 'en-JO', {style: 'currency', currency: 'JOD'}).format(product.price)), element('p', product.reason));
        const link = element('a', L('شوف الساعة والتفاصيل', 'View watch and details')); link.href = product.url; body.append(link); article.append(img, body); results.append(article);
      }
    } catch (error) { status.textContent = error.message || L('تعذر الاتصال بالمساعد.', 'Could not connect to the assistant.'); }
    finally { button.disabled = false; results.setAttribute('aria-busy', 'false'); }
  });
})();
